using System.Text;
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        string mode = context.Inputs.GetValueOrDefault("mode", "Encode Text to Base64");
        string text = context.Inputs.GetValueOrDefault("text", "");

        if (mode == "Encode Text to Base64")
        {
            if (string.IsNullOrEmpty(text))
                return ToolResult.FromText("Please enter some text to encode.");

            byte[] bytes = Encoding.UTF8.GetBytes(text);
            string base64 = Convert.ToBase64String(bytes);
            return ToolResult.FromText(base64);
        }

        if (mode == "Decode Base64 to Text")
        {
            if (string.IsNullOrWhiteSpace(text))
                return ToolResult.FromText("Please paste a Base64 string to decode.");

            string cleanBase64 = StripDataUriPrefix(text.Trim());
            byte[] bytes = Convert.FromBase64String(cleanBase64);
            string decoded = Encoding.UTF8.GetString(bytes);
            return ToolResult.FromText(decoded);
        }

        if (mode == "Encode File to Base64")
        {
            if (!context.Files.TryGetValue("file", out UploadedToolFile? uploaded))
                return ToolResult.FromText("Please select a file to encode.");

            string base64 = Convert.ToBase64String(uploaded.Bytes);
            string dataUri = $"data:{uploaded.MimeType};base64,{base64}";

            return ToolResult.FromFile(
                bytes: Encoding.UTF8.GetBytes(base64),
                fileName: uploaded.FileName + ".base64.txt",
                mimeType: "text/plain",
                preview: true,
                message: $"Encoded {uploaded.FileName} ({uploaded.Bytes.Length} bytes) to Base64."
            );
        }

        if (mode == "Decode Base64 to File")
        {
            if (string.IsNullOrWhiteSpace(text))
                return ToolResult.FromText("Please paste a Base64 string to decode into a file.");

            string trimmed = text.Trim();
            string mimeType = DetectMimeType(trimmed);
            string cleanBase64 = StripDataUriPrefix(trimmed);
            byte[] fileBytes = Convert.FromBase64String(cleanBase64);

            string fileName = context.Inputs.GetValueOrDefault("outputFileName", "decoded.bin").Trim();
            if (string.IsNullOrWhiteSpace(fileName))
                fileName = "decoded.bin";

            return ToolResult.FromFile(
                bytes: fileBytes,
                fileName: fileName,
                mimeType: mimeType,
                preview: true,
                message: $"Decoded {fileBytes.Length} bytes into {fileName}."
            );
        }

        return ToolResult.FromText("Unknown mode selected.");
    }

    private string StripDataUriPrefix(string input)
    {
        int commaIndex = input.IndexOf(',');
        if (input.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && commaIndex > 0)
            return input.Substring(commaIndex + 1);
        return input;
    }

    private string DetectMimeType(string input)
    {
        if (input.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            int semiIndex = input.IndexOf(';');
            if (semiIndex > 5)
                return input.Substring(5, semiIndex - 5);
        }
        return "application/octet-stream";
    }
}
