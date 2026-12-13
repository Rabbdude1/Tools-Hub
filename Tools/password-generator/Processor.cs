using System.Text;
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        string lengthStr = context.Inputs.GetValueOrDefault("lengthOfPassword", "12").Trim();
        string numberStr = context.Inputs.GetValueOrDefault("number", "1").Trim();

        if (!int.TryParse(lengthStr, out int length) || length <= 0)
            return ToolResult.FromText("Please enter a valid password length greater than 0.");

        if (!int.TryParse(numberStr, out int number) || number <= 0)
            return ToolResult.FromText("Please enter a valid number of passwords greater than 0.");

        string[] passwords = new string[number];

        for (int i = 0; i < number; i++)
        {
            passwords[i] = GetRandomPassword(length);
        }

        string output = "Passwords:";

        for (int i = 0; i < passwords.Length; i++)
        {
            output += "\n" + passwords[i];
        }

        return ToolResult.FromText(output);
    }

    private string GetRandomPassword(int length)
    {
        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < length; i++)
        {
            builder.Append((char)Random.Shared.Next(33, 127));
        }

        return builder.ToString();
    }
}