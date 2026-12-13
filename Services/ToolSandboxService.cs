using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Scripting;
using QRCoder;
using ToolsHub.API;

namespace ToolsHub.Services;

public class ToolSandboxService
{
    private readonly ConcurrentDictionary<string, (DateTime LastWrite, ScriptRunner<ToolResult> Runner)> _scriptCache = new();

    private readonly string[] _bannedIdentifiers =
    {
        "System.IO", "File", "Directory", "FileStream", "StreamReader", "StreamWriter",
        "Path", "Environment", "Process", "Assembly", "Activator", "AppDomain",
        "HttpClient", "WebClient", "Socket", "DllImport"
    };

    public async Task<ToolResult> ExecuteAsync(string toolDir, ToolExecutionRequest request, ToolInputParser inputParser)
    {
        string manifestPath = Path.Combine(toolDir, "manifest.json");
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException("Manifest missing.");

        using JsonDocument doc = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));
        JsonElement root = doc.RootElement;

        string entrypoint = root.TryGetProperty("entrypoint", out JsonElement ep) && ep.GetString() is string s && !string.IsNullOrWhiteSpace(s)
            ? s
            : "Processor.cs";

        string scriptPath = Path.GetFullPath(Path.Combine(toolDir, entrypoint));
        if (!scriptPath.StartsWith(toolDir + Path.DirectorySeparatorChar) || !File.Exists(scriptPath))
            throw new InvalidOperationException("Invalid C# entrypoint.");

        DateTime lastWrite = File.GetLastWriteTimeUtc(scriptPath);
        if (!_scriptCache.TryGetValue(scriptPath, out (DateTime LastWrite, ScriptRunner<ToolResult> Runner) cached) || cached.LastWrite != lastWrite)
        {
            string code = await File.ReadAllTextAsync(scriptPath);

            SyntaxTree tree = CSharpSyntaxTree.ParseText(code);
            SyntaxNode rootNode = await tree.GetRootAsync();
            string? forbidden = rootNode.DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Select((IdentifierNameSyntax id) => id.Identifier.Text)
                .FirstOrDefault((string name) => _bannedIdentifiers.Contains(name, StringComparer.Ordinal));

            if (forbidden != null)
                throw new UnauthorizedAccessException($"Security violation: '{forbidden}' is forbidden in tool scripts. Use context.ReadToolFile() instead.");

            ScriptOptions options = ScriptOptions.Default
                .WithReferences(
                    typeof(object).Assembly,
                    typeof(Enumerable).Assembly,
                    typeof(JsonSerializer).Assembly,
                    typeof(ToolResult).Assembly,
                    typeof(QRCodeGenerator).Assembly
                )
                .WithImports(
                    "System",
                    "System.Linq",
                    "System.Collections.Generic",
                    "System.Text",
                    "System.Text.Json",
                    "ToolsHub.API",
                    "QRCoder"
                );


            string wrappedCode = code + "\nreturn new Processor().Execute(Context);";
            Script<ToolResult> script = CSharpScript.Create<ToolResult>(wrappedCode, options, typeof(ToolGlobals));
            ScriptRunner<ToolResult> runner = script.CreateDelegate();
            cached = (lastWrite, runner);
            _scriptCache[scriptPath] = cached;
        }

        Dictionary<string, UploadedToolFile> uploadedFiles = new Dictionary<string, UploadedToolFile>();
        if (request.Files != null)
        {
            foreach (KeyValuePair<string, IncomingFilePayload> kvp in request.Files)
            {
                byte[] bytes = string.IsNullOrEmpty(kvp.Value.Base64Data)
                    ? Array.Empty<byte>()
                    : Convert.FromBase64String(kvp.Value.Base64Data);

                uploadedFiles[kvp.Key] = new UploadedToolFile(kvp.Value.FileName, kvp.Value.MimeType, bytes);
            }
        }

        Dictionary<string, string> parsedInputs = inputParser.ParseInputs(request.Inputs);
        ToolContext context = new ToolContext(toolDir, parsedInputs, uploadedFiles);
        return await cached.Runner(new ToolGlobals { Context = context });
    }
}
