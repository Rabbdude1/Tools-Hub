using System.Text.Json;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using ToolsHub.API;
using ToolsHub.Services;

namespace ToolsHub;

public class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        WebApplication app = builder.Build();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        string toolsRoot = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "Tools"));
        ToolDiscoveryService discovery = new ToolDiscoveryService(toolsRoot);
        ToolSandboxService sandbox = new ToolSandboxService();
        PythonSandboxService pythonSandbox = new PythonSandboxService();
        ToolInputParser inputParser = new ToolInputParser();

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(toolsRoot),
            RequestPath = "/tools-assets",
            OnPrepareResponse = (StaticFileResponseContext ctx) =>
            {
                if (ctx.File.Name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                    ctx.File.Name.EndsWith(".py", StringComparison.OrdinalIgnoreCase))
                {
                    ctx.Context.Response.StatusCode = 403;
                    ctx.Context.Response.ContentLength = 0;
                    ctx.Context.Response.Body = Stream.Null;
                }
            }
        });

        app.MapGet("/api/tools", () => Results.Ok(discovery.GetAllManifests()));

        app.MapGet("/api/featured", () => Results.Ok(discovery.GetFeaturedToolIds()));

        app.MapPost("/api/execute/{toolId}", async (string toolId, ToolExecutionRequest request) =>
        {
            string? toolDir = discovery.ResolveToolDirectory(toolId);
            if (toolDir == null)
                return Results.NotFound(new { error = "Tool not found." });

            try
            {
                string runtime = "csharp";
                string manifestPath = Path.Combine(toolDir, "manifest.json");
                if (File.Exists(manifestPath))
                {
                    using JsonDocument doc = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));
                    if (doc.RootElement.TryGetProperty("runtime", out JsonElement rtEl) && rtEl.ValueKind == JsonValueKind.String)
                    {
                        runtime = (rtEl.GetString() ?? "csharp").ToLowerInvariant();
                    }
                }

                ToolResult result = runtime == "python"
                    ? await pythonSandbox.ExecuteAsync(toolDir, request, inputParser)
                    : await sandbox.ExecuteAsync(toolDir, request, inputParser);

                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        app.Run();
    }
}
