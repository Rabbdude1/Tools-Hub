using QRCoder;
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        string content = context.Inputs.GetValueOrDefault("content", "").Trim();
        if (string.IsNullOrEmpty(content))
            return ToolResult.FromText("Please enter a URL or some text to generate a QR code.");

        int pixelsPerModule = int.TryParse(context.Inputs.GetValueOrDefault("size", "15"), out int parsedSize)
            ? parsedSize
            : 15;

        string colorChoice = context.Inputs.GetValueOrDefault("color", "Black");
        string format = context.Inputs.GetValueOrDefault("format", "SVG").ToUpperInvariant();

        string hexColor = colorChoice switch
        {
            "Navy Blue" => "#003366",
            "Dark Green" => "#065f46",
            "Crimson" => "#991b1b",
            _ => "#000000"
        };

        using QRCodeGenerator qrGenerator = new QRCodeGenerator();
        using QRCodeData qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);

        if (format == "PNG")
        {
            byte[] rgbColor = HexToRgb(hexColor);
            byte[] white = new byte[] { 255, 255, 255 };

            PngByteQRCode pngQr = new PngByteQRCode(qrCodeData);
            byte[] pngBytes = pngQr.GetGraphic(pixelsPerModule, rgbColor, white);

            return ToolResult.FromFile(
                bytes: pngBytes,
                fileName: "qrcode.png",
                mimeType: "image/png",
                preview: true,
                message: $"Generated PNG QR code ({pngBytes.Length} bytes)."
            );
        }
        else
        {
            SvgQRCode svgQr = new SvgQRCode(qrCodeData);
            string svgText = svgQr.GetGraphic(pixelsPerModule, hexColor, "#ffffff");
            byte[] svgBytes = Encoding.UTF8.GetBytes(svgText);

            return ToolResult.FromFile(
                bytes: svgBytes,
                fileName: "qrcode.svg",
                mimeType: "image/svg+xml",
                preview: true,
                message: $"Generated SVG QR code ({svgBytes.Length} bytes)."
            );
        }
    }

    private byte[] HexToRgb(string hex)
    {
        string clean = hex.TrimStart('#');
        byte r = Convert.ToByte(clean.Substring(0, 2), 16);
        byte g = Convert.ToByte(clean.Substring(2, 2), 16);
        byte b = Convert.ToByte(clean.Substring(4, 2), 16);
        return new byte[] { r, g, b };
    }
}
