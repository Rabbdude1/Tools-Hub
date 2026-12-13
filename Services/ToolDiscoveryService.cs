using System.Text.Json;

namespace ToolsHub.Services;

public class ToolDiscoveryService
{
    private readonly string _toolsRoot;

    public ToolDiscoveryService(string toolsRoot)
    {
        _toolsRoot = toolsRoot;
        Directory.CreateDirectory(_toolsRoot);
    }

    public List<JsonElement> GetAllManifests()
    {
        List<JsonElement> manifests = new List<JsonElement>();
        foreach (string dir in Directory.GetDirectories(_toolsRoot))
        {
            string manifestFile = Path.Combine(dir, "manifest.json");
            if (File.Exists(manifestFile))
            {
                string json = File.ReadAllText(manifestFile);
                manifests.Add(JsonSerializer.Deserialize<JsonElement>(json));
            }
        }
        return manifests;
    }

    public List<string> GetFeaturedToolIds()
    {
        string featuredPath = Path.Combine(_toolsRoot, "FeaturedTools.json");
        if (!File.Exists(featuredPath))
            return new List<string>();

        string json = File.ReadAllText(featuredPath);
        return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
    }

    public string? ResolveToolDirectory(string toolId)
    {
        string safeToolId = Path.GetFileName(toolId);
        string toolDir = Path.GetFullPath(Path.Combine(_toolsRoot, safeToolId));
        if (!toolDir.StartsWith(_toolsRoot + Path.DirectorySeparatorChar) || !Directory.Exists(toolDir))
            return null;
        return toolDir;
    }
}