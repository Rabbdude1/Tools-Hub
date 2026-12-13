using System.Text;
using ToolsHub.API;

public class Processor
{
    private static readonly Dictionary<char, string> TextToMorseMap = new Dictionary<char, string>
    {
        ['A'] = ".-",   ['B'] = "-...", ['C'] = "-.-.", ['D'] = "-..",  ['E'] = ".",
        ['F'] = "..-.", ['G'] = "--.",  ['H'] = "....", ['I'] = "..",   ['J'] = ".---",
        ['K'] = "-.-",  ['L'] = ".-..", ['M'] = "--",   ['N'] = "-.",   ['O'] = "---",
        ['P'] = ".--.", ['Q'] = "--.-", ['R'] = ".-.",  ['S'] = "...",  ['T'] = "-",
        ['U'] = "..-",  ['V'] = "...-", ['W'] = ".--",  ['X'] = "-..-", ['Y'] = "-.--",
        ['Z'] = "--..",
        ['0'] = "-----", ['1'] = ".----", ['2'] = "..---", ['3'] = "...--", ['4'] = "....-",
        ['5'] = ".....", ['6'] = "-....", ['7'] = "--...", ['8'] = "---..", ['9'] = "----.",
        ['.'] = ".-.-.-", [','] = "--..--", ['?'] = "..--..", ['!'] = "-.-.--",
        ['/'] = "-..-.",  ['('] = "-.--.",  [')'] = "-.--.-", ['&'] = ".-...",
        [':'] = "---...", [';'] = "-.-.-.", ['='] = "-...-",  ['+'] = ".-.-.",
        ['-'] = "-....-", ['_'] = "..--.-", ['"'] = ".-..-.", ['$'] = "...-..-",
        ['@'] = ".--.-."
    };

    private static readonly Dictionary<string, char> MorseToTextMap = BuildReverseMap();

    private static Dictionary<string, char> BuildReverseMap()
    {
        Dictionary<string, char> map = new Dictionary<string, char>();
        foreach (KeyValuePair<char, string> pair in TextToMorseMap)
        {
            map[pair.Value] = pair.Key;
        }
        return map;
    }

    public ToolResult Execute(ToolContext context)
    {
        string mode = context.Inputs.GetValueOrDefault("mode", "Text to Morse");
        string input = context.Inputs.GetValueOrDefault("input", "").Trim();
        bool generateAudio = context.Inputs.GetValueOrDefault("generateAudio", "true") == "true";

        if (string.IsNullOrEmpty(input))
            return ToolResult.FromText("Please enter some text or Morse code to translate.");

        if (mode == "Morse to Text")
        {
            string decoded = DecodeMorse(input);
            return ToolResult.FromText(decoded);
        }

        string morse = EncodeText(input);

        if (generateAudio)
        {
            byte[] wavBytes = SynthesizeMorseWav(morse);
            return ToolResult.FromFile(
                bytes: wavBytes,
                fileName: "morse-code.wav",
                mimeType: "audio/wav",
                preview: true,
                message: morse
            );
        }

        return ToolResult.FromText(morse);
    }

    private string EncodeText(string text)
    {
        string[] words = text.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<string> encodedWords = new List<string>();

        foreach (string word in words)
        {
            List<string> letters = new List<string>();
            foreach (char ch in word)
            {
                if (TextToMorseMap.TryGetValue(ch, out string? code))
                    letters.Add(code);
                else
                    letters.Add("?");
            }
            encodedWords.Add(string.Join(" ", letters));
        }

        return string.Join(" / ", encodedWords);
    }

    private string DecodeMorse(string morseInput)
    {
        string normalized = morseInput
            .Replace('·', '.')
            .Replace('•', '.')
            .Replace('−', '-')
            .Replace('—', '-');

        string[] words = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        List<string> decodedWords = new List<string>();

        foreach (string word in words)
        {
            string[] tokens = word.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            StringBuilder sb = new StringBuilder();
            foreach (string token in tokens)
            {
                if (MorseToTextMap.TryGetValue(token, out char ch))
                    sb.Append(ch);
                else
                    sb.Append('?');
            }
            decodedWords.Add(sb.ToString());
        }

        return string.Join(" ", decodedWords);
    }

    private byte[] SynthesizeMorseWav(string morse)
    {
        const int sampleRate = 22050;
        const double frequency = 650.0;
        const double dotSeconds = 0.075;

        int dotSamples = (int)(sampleRate * dotSeconds);
        int dashSamples = dotSamples * 3;
        int intraSymbolGap = dotSamples;
        int letterGap = dotSamples * 3;
        int wordGap = dotSamples * 7;

        List<short> samples = new List<short>();

        void AddTone(int count)
        {
            int fadeSamples = Math.Min(80, count / 4);
            for (int i = 0; i < count; i++)
            {
                double envelope = 1.0;
                if (i < fadeSamples) envelope = (double)i / fadeSamples;
                else if (i > count - fadeSamples) envelope = (double)(count - i) / fadeSamples;

                double value = Math.Sin(2.0 * Math.PI * frequency * i / sampleRate) * envelope;
                samples.Add((short)(value * 16000));
            }
        }

        void AddSilence(int count)
        {
            for (int i = 0; i < count; i++) samples.Add(0);
        }

        string[] words = morse.Split(" / ", StringSplitOptions.RemoveEmptyEntries);
        for (int w = 0; w < words.Length; w++)
        {
            string[] letters = words[w].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int l = 0; l < letters.Length; l++)
            {
                string symbols = letters[l];
                for (int s = 0; s < symbols.Length; s++)
                {
                    if (symbols[s] == '.') AddTone(dotSamples);
                    else if (symbols[s] == '-') AddTone(dashSamples);

                    if (s < symbols.Length - 1) AddSilence(intraSymbolGap);
                }
                if (l < letters.Length - 1) AddSilence(letterGap);
            }
            if (w < words.Length - 1) AddSilence(wordGap);
        }

        int dataSize = samples.Count * 2;
        byte[] wav = new byte[44 + dataSize];

        Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BitConverter.GetBytes(36 + dataSize).CopyTo(wav, 4);
        Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
        Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
        BitConverter.GetBytes(16).CopyTo(wav, 16);
        BitConverter.GetBytes((short)1).CopyTo(wav, 20);
        BitConverter.GetBytes((short)1).CopyTo(wav, 22);
        BitConverter.GetBytes(sampleRate).CopyTo(wav, 24);
        BitConverter.GetBytes(sampleRate * 2).CopyTo(wav, 28);
        BitConverter.GetBytes((short)2).CopyTo(wav, 32);
        BitConverter.GetBytes((short)16).CopyTo(wav, 34);
        Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BitConverter.GetBytes(dataSize).CopyTo(wav, 40);

        for (int i = 0; i < samples.Count; i++)
        {
            BitConverter.GetBytes(samples[i]).CopyTo(wav, 44 + i * 2);
        }

        return wav;
    }
}
