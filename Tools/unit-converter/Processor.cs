using ToolsHub.API;

public class Processor
{
    private static readonly Dictionary<string, double> LengthToMetres = new Dictionary<string, double>
    {
        ["Millimetres (mm)"] = 0.001,
        ["Centimetres (cm)"] = 0.01,
        ["Metres (m)"] = 1.0,
        ["Kilometres (km)"] = 1000.0,
        ["Inches (in)"] = 0.0254,
        ["Feet (ft)"] = 0.3048,
        ["Yards (yd)"] = 0.9144,
        ["Miles (mi)"] = 1609.344
    };

    private static readonly Dictionary<string, double> WeightToGrams = new Dictionary<string, double>
    {
        ["Grams (g)"] = 1.0,
        ["Kilograms (kg)"] = 1000.0,
        ["Ounces (oz)"] = 28.349523125,
        ["Pounds (lb)"] = 453.59237,
        ["Stone (st)"] = 6350.29318
    };

    private static readonly HashSet<string> TemperatureUnits = new HashSet<string>
    {
        "Celsius (°C)", "Fahrenheit (°F)", "Kelvin (K)"
    };

    public ToolResult Execute(ToolContext context)
    {
        string valueStr = context.Inputs.GetValueOrDefault("value", "0").Trim();
        if (!double.TryParse(valueStr, out double value))
            return ToolResult.FromText("Please enter a valid number to convert.");

        string fromUnit = context.Inputs.GetValueOrDefault("fromUnit", "Kilometres (km)");
        string toUnit = context.Inputs.GetValueOrDefault("toUnit", "Miles (mi)");

        if (LengthToMetres.ContainsKey(fromUnit) && LengthToMetres.ContainsKey(toUnit))
        {
            double metres = value * LengthToMetres[fromUnit];
            double result = metres / LengthToMetres[toUnit];
            return ToolResult.FromText($"{value:G} {fromUnit} = {Math.Round(result, 6):G} {toUnit}");
        }

        if (WeightToGrams.ContainsKey(fromUnit) && WeightToGrams.ContainsKey(toUnit))
        {
            double grams = value * WeightToGrams[fromUnit];
            double result = grams / WeightToGrams[toUnit];
            return ToolResult.FromText($"{value:G} {fromUnit} = {Math.Round(result, 6):G} {toUnit}");
        }

        if (TemperatureUnits.Contains(fromUnit) && TemperatureUnits.Contains(toUnit))
        {
            double celsius = fromUnit switch
            {
                "Fahrenheit (°F)" => (value - 32.0) * 5.0 / 9.0,
                "Kelvin (K)" => value - 273.15,
                _ => value
            };

            double result = toUnit switch
            {
                "Fahrenheit (°F)" => (celsius * 9.0 / 5.0) + 32.0,
                "Kelvin (K)" => celsius + 273.15,
                _ => celsius
            };

            return ToolResult.FromText($"{value:G} {fromUnit} = {Math.Round(result, 4):G} {toUnit}");
        }

        return ToolResult.FromText($"Cannot convert between different measurement types ({fromUnit} and {toUnit}). Please pick two units from the same category (Length, Weight, or Temperature).");
    }
}
