using System.Text;
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        string numberStr = context.Inputs.GetValueOrDefault("number", "1").Trim();
        if (!int.TryParse(numberStr, out int number) || number <= 0 || number > 100)
            return ToolResult.FromText("Please enter a valid number greater than 0.");
        
        string uppercaseStr = context.Inputs.GetValueOrDefault("uppercase", "true").Trim();
        if (!bool.TryParse(uppercaseStr, out bool uppercase))
            return ToolResult.FromText("Error.");
        
        string hyphensStr = context.Inputs.GetValueOrDefault("hyphens", "true").Trim();
        if (!bool.TryParse(hyphensStr, out bool hyphens))
            return ToolResult.FromText("Error.");
        
        string wrapStr = context.Inputs.GetValueOrDefault("wrap", "true").Trim();
        if (!bool.TryParse(wrapStr, out bool wrap))
            return ToolResult.FromText("Error.");
        
        string[] uuids = new string[number];

        for (int i = 0; i < number; i++)
        {
            Guid guid = Guid.NewGuid();
            string uuid = hyphens ? guid.ToString("D") : guid.ToString("N");

            if (wrap)
                uuid = "{" + uuid + "}";

            if (uppercase)
                uuid = uuid.ToUpperInvariant();
            else
                uuid = uuid.ToLowerInvariant();

            uuids[i] = uuid;
        }

        string output = "UUIDS:";
        
        for (int i = 0; i < uuids.Length; i++)
        {
            output += "\n" + uuids[i];
        }

        return ToolResult.FromText(output);
    }
}