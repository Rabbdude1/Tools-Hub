namespace ToolsHub.Services;

public class ToolInputParser
{
    private readonly Dictionary<string, Func<string, string>> _handlers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["text"] = (string val) => val,
        ["textarea"] = (string val) => val,
        ["select"] = (string val) => val,
        ["int"] = (string val) => int.TryParse(val, out int parsed) ? parsed.ToString() : "0",
        ["float"] = (string val) => double.TryParse(val, out double parsed) ? parsed.ToString() : "0",
        ["slider"] = (string val) => double.TryParse(val, out double parsed) ? parsed.ToString() : "0",
        ["checkbox"] = (string val) => bool.TryParse(val, out bool parsed) && parsed ? "true" : "false"
    };

    public void RegisterType(string typeName, Func<string, string> normalizer)
    {
        _handlers[typeName] = normalizer;
    }

    public Dictionary<string, string> ParseInputs(Dictionary<string, string>? rawInputs)
    {
        Dictionary<string, string> clean = new Dictionary<string, string>();
        if (rawInputs == null) return clean;

        foreach (KeyValuePair<string, string> kvp in rawInputs)
        {
            clean[kvp.Key] = kvp.Value;
        }
        return clean;
    }
}