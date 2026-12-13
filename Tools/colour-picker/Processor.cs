using System.Globalization;
using System.Text;
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        // 1. Read the HEX colour sent from the visual picker (e.g., "#0066CC")
        string rawHex = context.Inputs.GetValueOrDefault("pickedColor", "#0066CC").Trim();
        string cleanHex = rawHex.TrimStart('#');

        // Expand 3-digit shorthand HEX (e.g. "F0A" -> "FF00AA")
        if (cleanHex.Length == 3)
        {
            cleanHex = $"{cleanHex[0]}{cleanHex[0]}{cleanHex[1]}{cleanHex[1]}{cleanHex[2]}{cleanHex[2]}";
        }

        if (cleanHex.Length != 6 || !int.TryParse(cleanHex, NumberStyles.HexNumber, null, out _))
        {
            return ToolResult.FromText("Please enter a valid 3-digit or 6-digit HEX colour (e.g. #0066CC).");
        }

        string hexUpper = "#" + cleanHex.ToUpperInvariant();

        // 2. Convert HEX pairs into Red, Green, and Blue (0–255)
        int r = Convert.ToInt32(cleanHex.Substring(0, 2), 16);
        int g = Convert.ToInt32(cleanHex.Substring(2, 2), 16);
        int b = Convert.ToInt32(cleanHex.Substring(4, 2), 16);

        // 3. Convert RGB into HSL and CMYK
        (int h, int s, int l) = RgbToHsl(r, g, b);
        (int c, int m, int y, int k) = RgbToCmyk(r, g, b);

        string rgbText = $"rgb({r}, {g}, {b})";
        string hslText = $"hsl({h}, {s}%, {l}%)";
        string cmykText = $"cmyk({c}%, {m}%, {y}%, {k}%)";

        // 4. Pick black or white text for the SVG swatch based on perceived brightness
        double brightness = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
        string textColor = brightness > 0.55 ? "#111827" : "#FFFFFF";

        // 5. Build a downloadable SVG swatch with live preview
        string svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 480 230"" width=""480"" height=""230"">
  <rect width=""480"" height=""230"" rx=""16"" fill=""{hexUpper}""/>
  <text x=""28"" y=""62"" font-family=""monospace"" font-size=""34"" font-weight=""700"" fill=""{textColor}"">{hexUpper}</text>
  <text x=""28"" y=""110"" font-family=""monospace"" font-size=""19"" fill=""{textColor}"" opacity=""0.9"">{rgbText}</text>
  <text x=""28"" y=""145"" font-family=""monospace"" font-size=""19"" fill=""{textColor}"" opacity=""0.9"">{hslText}</text>
  <text x=""28"" y=""180"" font-family=""monospace"" font-size=""19"" fill=""{textColor}"" opacity=""0.9"">{cmykText}</text>
</svg>";

        string summary = $"HEX:  {hexUpper}\nRGB:  {rgbText}\nHSL:  {hslText}\nCMYK: {cmykText}";
        byte[] svgBytes = Encoding.UTF8.GetBytes(svg);

        return ToolResult.FromFile(
            bytes: svgBytes,
            fileName: $"swatch-{cleanHex.ToLowerInvariant()}.svg",
            mimeType: "image/svg+xml",
            preview: true,
            message: summary
        );
    }

    private (int h, int s, int l) RgbToHsl(int r, int g, int b)
    {
        double rd = r / 255.0;
        double gd = g / 255.0;
        double bd = b / 255.0;

        double max = Math.Max(rd, Math.Max(gd, bd));
        double min = Math.Min(rd, Math.Min(gd, bd));
        double h = 0;
        double s = 0;
        double l = (max + min) / 2.0;

        if (max != min)
        {
            double d = max - min;
            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

            if (max == rd)
                h = (gd - bd) / d + (gd < bd ? 6 : 0);
            else if (max == gd)
                h = (bd - rd) / d + 2;
            else
                h = (rd - gd) / d + 4;

            h /= 6.0;
        }

        return ((int)Math.Round(h * 360), (int)Math.Round(s * 100), (int)Math.Round(l * 100));
    }

    private (int c, int m, int y, int k) RgbToCmyk(int r, int g, int b)
    {
        if (r == 0 && g == 0 && b == 0)
            return (0, 0, 0, 100);

        double rd = r / 255.0;
        double gd = g / 255.0;
        double bd = b / 255.0;

        double k = 1.0 - Math.Max(rd, Math.Max(gd, bd));
        double c = (1.0 - rd - k) / (1.0 - k);
        double m = (1.0 - gd - k) / (1.0 - k);
        double y = (1.0 - bd - k) / (1.0 - k);

        return (
            (int)Math.Round(c * 100),
            (int)Math.Round(m * 100),
            (int)Math.Round(y * 100),
            (int)Math.Round(k * 100)
        );
    }
}
