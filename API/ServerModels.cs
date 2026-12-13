using ToolsHub.API;

namespace ToolsHub;

public class ToolExecutionRequest
{
    public Dictionary<string, string>? Inputs { get; set; }
    public Dictionary<string, IncomingFilePayload>? Files { get; set; }
}

public class IncomingFilePayload
{
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = "application/octet-stream";
    public string Base64Data { get; set; } = string.Empty;
}

public class ToolGlobals
{
    public ToolContext Context { get; set; } = default!;
}