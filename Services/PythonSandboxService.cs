using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ToolsHub.API;

namespace ToolsHub.Services;

public class PythonSandboxService
{
    private const int TimeoutMilliseconds = 5000;

    private const string RunnerScript = """
import ast
import base64
import json
import os
import sys

BLOCKED_MODULES = {
    "os", "sys", "subprocess", "shutil", "socket", "http", "urllib",
    "ftplib", "smtplib", "telnetlib", "ctypes", "importlib", "pathlib",
    "pty", "fcntl", "resource", "signal", "multiprocessing", "threading"
}

BLOCKED_CALLS = {"eval", "exec", "compile", "__import__", "open"}

def validate_ast(source_code):
    tree = ast.parse(source_code)
    for node in ast.walk(tree):
        if isinstance(node, ast.Import):
            for alias in node.names:
                if alias.name.split(".")[0] in BLOCKED_MODULES:
                    raise PermissionError(f"Blocked module import: '{alias.name}'")
        elif isinstance(node, ast.ImportFrom):
            if node.module and node.module.split(".")[0] in BLOCKED_MODULES:
                raise PermissionError(f"Blocked module import: '{node.module}'")
        elif isinstance(node, ast.Call):
            if isinstance(node.func, ast.Name) and node.func.id in BLOCKED_CALLS:
                raise PermissionError(f"Blocked built-in function: '{node.func.id}()'")

class UploadedToolFile:
    def __init__(self, data):
        self.file_name = data.get("fileName", "")
        self.mime_type = data.get("mimeType", "application/octet-stream")
        b64 = data.get("base64Data", "")
        self.bytes = base64.b64decode(b64) if b64 else b""

class ToolContext:
    def __init__(self, tool_dir, payload):
        self._tool_dir = os.path.abspath(tool_dir)
        self.inputs = payload.get("inputs") or {}
        raw_files = payload.get("files") or {}
        self.files = {k: UploadedToolFile(v) for k, v in raw_files.items()}

    def _safe_path(self, relative_path):
        if os.path.isabs(relative_path) or ".." in relative_path.replace("\\", "/").split("/"):
            raise PermissionError("Access outside tool directory is denied.")
        full = os.path.abspath(os.path.join(self._tool_dir, relative_path))
        if not full.startswith(self._tool_dir + os.sep) and full != self._tool_dir:
            raise PermissionError("Access outside tool directory is denied.")
        return full

    def read_tool_text(self, relative_path):
        with open(self._safe_path(relative_path), "r", encoding="utf-8") as f:
            return f.read()

    def read_tool_bytes(self, relative_path):
        with open(self._safe_path(relative_path), "rb") as f:
            return f.read()

    def write_tool_text(self, relative_path, content):
        with open(self._safe_path(relative_path), "w", encoding="utf-8") as f:
            f.write(content)

class ToolResult:
    def __init__(self, output="", file_obj=None):
        self.output = output
        self.file = file_obj

    @staticmethod
    def from_text(text):
        return ToolResult(output=str(text))

    @staticmethod
    def from_file(data_bytes, file_name, mime_type="application/octet-stream", preview=False, message=""):
        if isinstance(data_bytes, str):
            data_bytes = data_bytes.encode("utf-8")
        return ToolResult(
            output=message,
            file_obj={
                "fileName": file_name,
                "mimeType": mime_type,
                "base64Data": base64.b64encode(data_bytes).decode("ascii"),
                "preview": bool(preview)
            }
        )

def main():
    envelope = json.loads(sys.stdin.read())
    script_path = envelope["scriptPath"]
    tool_dir = envelope["toolDir"]
    payload = envelope["payload"]

    with open(script_path, "r", encoding="utf-8") as f:
        source_code = f.read()

    validate_ast(source_code)

    safe_builtins = dict(__builtins__.__dict__) if hasattr(__builtins__, "__dict__") else dict(__builtins__)
    for blocked in BLOCKED_CALLS:
        safe_builtins.pop(blocked, None)

    namespace = {
        "__builtins__": safe_builtins,
        "ToolContext": ToolContext,
        "ToolResult": ToolResult,
        "UploadedToolFile": UploadedToolFile
    }

    exec(compile(source_code, script_path, "exec"), namespace)

    if "execute" not in namespace or not callable(namespace["execute"]):
        raise RuntimeError("Processor.py must define 'def execute(context):'")

    res = namespace["execute"](ToolContext(tool_dir, payload))

    if isinstance(res, ToolResult):
        out = {"output": res.output, "file": res.file}
    elif isinstance(res, dict):
        out = {"output": res.get("output", ""), "file": res.get("file")}
    else:
        out = {"output": str(res), "file": None}

    sys.stdout.write(json.dumps(out))

if __name__ == "__main__":
    try:
        main()
    except Exception as ex:
        sys.stderr.write(f"{type(ex).__name__}: {ex}")
        sys.exit(1)
""";

    public async Task<ToolResult> ExecuteAsync(string toolDir, ToolExecutionRequest request, ToolInputParser inputParser)
    {
        string manifestPath = Path.Combine(toolDir, "manifest.json");
        using JsonDocument manifestDoc = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));
        JsonElement manifestRoot = manifestDoc.RootElement;

        string entrypoint = "Processor.py";
        if (manifestRoot.TryGetProperty("entrypoint", out JsonElement epEl) && !string.IsNullOrWhiteSpace(epEl.GetString()))
        {
            entrypoint = epEl.GetString()!;
        }

        string scriptPath = Path.GetFullPath(Path.Combine(toolDir, entrypoint));
        if (!File.Exists(scriptPath))
            throw new FileNotFoundException($"Python script not found: {entrypoint}");

        string pythonExe = OperatingSystem.IsWindows() ? "python" : "python3";

        string envelopeJson = JsonSerializer.Serialize(new
        {
            scriptPath,
            toolDir = Path.GetFullPath(toolDir),
            payload = request
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = pythonExe,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardInputEncoding = Encoding.UTF8,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        psi.ArgumentList.Add("-I");
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add(RunnerScript);

        using Process process = new Process();
        process.StartInfo = psi;

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Could not start '{pythonExe}'. Ensure Python 3 is installed and added to PATH. ({ex.Message})");
        }

        await process.StandardInput.WriteAsync(envelopeJson);
        process.StandardInput.Close();

        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();

        using CancellationTokenSource cts = new CancellationTokenSource(TimeoutMilliseconds);
        try
        {
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (Exception)
            {
                // Process already exited
            }
            throw new TimeoutException($"Python tool timed out after {TimeoutMilliseconds / 1000}s.");
        }

        string stdout = await stdoutTask;
        string stderr = await stderrTask;

        if (process.ExitCode != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr) ? "Python execution failed." : stderr.Trim());

        using JsonDocument doc = JsonDocument.Parse(stdout);
        JsonElement root = doc.RootElement;

        string outputText = root.TryGetProperty("output", out JsonElement outEl) ? outEl.GetString() ?? "" : "";
        ToolFile? fileResult = null;

        if (root.TryGetProperty("file", out JsonElement fileEl) && fileEl.ValueKind == JsonValueKind.Object)
        {
            fileResult = new ToolFile
            {
                FileName = fileEl.GetProperty("fileName").GetString() ?? "download.bin",
                MimeType = fileEl.GetProperty("mimeType").GetString() ?? "application/octet-stream",
                Base64Data = fileEl.GetProperty("base64Data").GetString() ?? "",
                Preview = fileEl.TryGetProperty("preview", out JsonElement prevEl) && prevEl.GetBoolean()
            };
        }

        return new ToolResult
        {
            Output = outputText,
            File = fileResult
        };
    }
}
