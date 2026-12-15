using System.Security.Cryptography;
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        string dieType = context.Inputs.GetValueOrDefault("dieType", "d6 (6-sided)");
        string countStr = context.Inputs.GetValueOrDefault("count", "1").Trim();
        string customSidesStr = context.Inputs.GetValueOrDefault("customSides", "6").Trim();
        string modifierStr = context.Inputs.GetValueOrDefault("modifier", "0").Trim();

        if (!int.TryParse(countStr, out int count) || count < 1 || count > 100)
            return ToolResult.FromText("Please enter a valid number of dice/coins between 1 and 100.");

        if (!int.TryParse(modifierStr, out int modifier))
            modifier = 0;

        if (dieType == "Coin Flip (Heads / Tails)")
        {
            string[] flips = new string[count];
            int heads = 0;
            int tails = 0;

            for (int i = 0; i < count; i++)
            {
                bool isHeads = RandomNumberGenerator.GetInt32(0, 2) == 0;
                if (isHeads)
                {
                    flips[i] = "Heads";
                    heads++;
                }
                else
                {
                    flips[i] = "Tails";
                    tails++;
                }
            }

            string flipOutput = $"Flipped {count} coin(s):\n" +
                                $"Heads: {heads} | Tails: {tails}\n\n" +
                                $"Results: {string.Join(", ", flips)}";

            return ToolResult.FromText(flipOutput);
        }

        int sides = dieType switch
        {
            "d4 (4-sided)" => 4,
            "d6 (6-sided)" => 6,
            "d8 (8-sided)" => 8,
            "d10 (10-sided)" => 10,
            "d12 (12-sided)" => 12,
            "d20 (20-sided)" => 20,
            "d100 (Percentile)" => 100,
            _ => 0
        };

        if (sides == 0)
        {
            if (!int.TryParse(customSidesStr, out sides) || sides < 2 || sides > 10000)
                return ToolResult.FromText("Please enter a valid number of custom sides between 2 and 10,000.");
        }

        int[] rolls = new int[count];
        int rawSum = 0;

        for (int i = 0; i < count; i++)
        {
            int roll = RandomNumberGenerator.GetInt32(1, sides + 1);
            rolls[i] = roll;
            rawSum += roll;
        }

        int finalTotal = rawSum + modifier;
        string modLabel = modifier == 0 ? "" : (modifier > 0 ? $" + {modifier}" : $" - {Math.Abs(modifier)}");
        string breakdown = modifier == 0
            ? $"[{string.Join(", ", rolls)}]"
            : $"[{string.Join(", ", rolls)}] (raw: {rawSum}{modLabel})";

        string output = $"Rolled {count}d{sides}{modLabel}\n" +
                        $"Total: {finalTotal}\n" +
                        $"Rolls: {breakdown}";

        return ToolResult.FromText(output);
    }
}
