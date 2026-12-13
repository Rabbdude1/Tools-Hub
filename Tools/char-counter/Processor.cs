using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        string text = context.Inputs.GetValueOrDefault("text", "");
        return ToolResult.FromText($"Characters: {text.Length}");
    }
}
