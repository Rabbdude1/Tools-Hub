namespace ToolsHub.API;

public class UploadedToolFile
{
    public string FileName { get; }
    public string MimeType { get; }
    public byte[] Bytes { get; }

    public UploadedToolFile(string fileName, string mimeType, byte[] bytes)
    {
        FileName = fileName;
        MimeType = mimeType;
        Bytes = bytes;
    }
}

public class ToolResult
{
    public string? Output { get; set; }
    public ToolFile? File { get; set; }

    public static ToolResult FromText(string text) => new ToolResult { Output = text };

    public static ToolResult FromFile(byte[] bytes, string fileName, string mimeType, bool preview = true, string? message = null)
    {
        return new ToolResult
        {
            Output = message ?? $"Generated {fileName}",
            File = new ToolFile
            {
                Base64Data = Convert.ToBase64String(bytes),
                FileName = fileName,
                MimeType = mimeType,
                Preview = preview
            }
        };
    }
}

public class ToolFile
{
    public string? Base64Data { get; set; }
    public string FileName { get; set; } = "download.bin";
    public string MimeType { get; set; } = "application/octet-stream";
    public bool Preview { get; set; }
}

public class ToolContext
{
    private readonly string _toolDir;
    public IReadOnlyDictionary<string, string> Inputs { get; }
    public IReadOnlyDictionary<string, UploadedToolFile> Files { get; }

    public ToolContext(string toolDir, Dictionary<string, string> inputs, Dictionary<string, UploadedToolFile> files)
    {
        _toolDir = toolDir;
        Inputs = inputs;
        Files = files;
    }

    public string ReadToolFile(string relativePath)
    {
        string fullPath = Path.GetFullPath(Path.Combine(_toolDir, relativePath));
        if (!fullPath.StartsWith(_toolDir + Path.DirectorySeparatorChar))
            throw new UnauthorizedAccessException("Access denied: Path escapes tool sandbox.");
        return File.ReadAllText(fullPath);
    }

    public byte[] ReadToolBytes(string relativePath)
    {
        string fullPath = Path.GetFullPath(Path.Combine(_toolDir, relativePath));
        if (!fullPath.StartsWith(_toolDir + Path.DirectorySeparatorChar))
            throw new UnauthorizedAccessException("Access denied: Path escapes tool sandbox.");
        return File.ReadAllBytes(fullPath);
    }

    public void WriteToolFile(string relativePath, string content)
    {
        string fullPath = Path.GetFullPath(Path.Combine(_toolDir, relativePath));
        if (!fullPath.StartsWith(_toolDir + Path.DirectorySeparatorChar))
            throw new UnauthorizedAccessException("Access denied: Path escapes tool sandbox.");
        File.WriteAllText(fullPath, content);
    }
}
