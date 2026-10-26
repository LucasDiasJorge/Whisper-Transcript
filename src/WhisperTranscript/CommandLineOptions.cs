using System;
using Whisper.net.Ggml;

internal sealed class CommandLineOptions
{
    private CommandLineOptions(GgmlType model, string language, string output, int chunkSeconds)
    {
        Model = model;
        Language = language;
        Output = output;
        ChunkSeconds = chunkSeconds;
    }

    public GgmlType Model { get; }

    public string Language { get; }

    public string Output { get; }

    public int ChunkSeconds { get; }

    public static CommandLineOptions Parse(string[] args)
    {
        GgmlType model = GgmlType.Base;
        string language = "pt";
        string output = "transcricao.txt";
        int chunkSeconds = 5;

        for (int index = 0; index < args.Length; index += 2)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException($"Valor ausente para {args[index]}");
            }

            string value = args[index + 1];
            switch (args[index])
            {
                case "--model":
                    model = Enum.Parse<GgmlType>(value, ignoreCase: true);
                    break;
                case "--lang":
                    language = value;
                    break;
                case "--out":
                    output = value;
                    break;
                case "--chunk":
                    chunkSeconds = int.Parse(value);
                    break;
                default:
                    throw new ArgumentException($"Argumento desconhecido: {args[index]}");
            }
        }

        if (chunkSeconds <= 0)
        {
            throw new ArgumentException("--chunk deve ser maior que zero.");
        }

        return new CommandLineOptions(model, language, output, chunkSeconds);
    }
}
