using System.Threading.Channels;
using NAudio.Wave;
using Whisper.net;
using Whisper.net.Ggml;

const int SampleRate = 16000; // Whisper exige 16 kHz mono

var options = Options.Parse(args);
var modelPath = await EnsureModelAsync(options.Model);

using var factory = WhisperFactory.FromPath(modelPath);
await using var processor = factory.CreateBuilder()
    .WithLanguage(options.Language)
    .Build();

var chunks = Channel.CreateUnbounded<float[]>();
var samplesPerChunk = SampleRate * options.ChunkSeconds;
var buffer = new List<float>(samplesPerChunk);

using var waveIn = new WaveIn
{
    WaveFormat = new WaveFormat(SampleRate, 16, 1),
    BufferMilliseconds = 100
};

waveIn.DataAvailable += (_, e) =>
{
    for (var i = 0; i + 1 < e.BytesRecorded; i += 2)
        buffer.Add(BitConverter.ToInt16(e.Buffer, i) / 32768f);

    if (buffer.Count >= samplesPerChunk)
    {
        chunks.Writer.TryWrite(buffer.ToArray());
        buffer.Clear();
    }
};

waveIn.RecordingStopped += (_, _) =>
{
    if (buffer.Count > 0)
        chunks.Writer.TryWrite(buffer.ToArray());
    chunks.Writer.TryComplete();
};

var outputPath = Path.GetFullPath(options.Output);
await using var writer = new StreamWriter(outputPath, append: true) { AutoFlush = true };

var transcription = Task.Run(async () =>
{
    await foreach (var samples in chunks.Reader.ReadAllAsync())
    {
        await foreach (var segment in processor.ProcessAsync(samples))
        {
            var text = segment.Text.Trim();
            if (text.Length == 0)
                continue;

            var line = $"[{DateTime.Now:HH:mm:ss}] {text}";
            Console.WriteLine(line);
            await writer.WriteLineAsync(line);
        }
    }
});

var stopRequested = new TaskCompletionSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stopRequested.TrySetResult();
};
_ = Task.Run(() =>
{
    Console.ReadLine();
    stopRequested.TrySetResult();
});

waveIn.StartRecording();
Console.WriteLine($"Gravando (modelo {options.Model}, idioma {options.Language}). Saida: {outputPath}");
Console.WriteLine("Pressione Enter ou Ctrl+C para parar.");

await stopRequested.Task;
waveIn.StopRecording();
await transcription;
Console.WriteLine("Transcricao finalizada.");

static async Task<string> EnsureModelAsync(GgmlType type)
{
    var modelsDir = Path.Combine(AppContext.BaseDirectory, "models");
    var path = Path.Combine(modelsDir, $"ggml-{type.ToString().ToLowerInvariant()}.bin");
    if (File.Exists(path))
        return path;

    Directory.CreateDirectory(modelsDir);
    Console.WriteLine($"Baixando modelo {type}...");
    var tempPath = path + ".tmp";
    await using (var model = await WhisperGgmlDownloader.Default.GetGgmlModelAsync(type))
    await using (var file = File.Create(tempPath))
        await model.CopyToAsync(file);
    File.Move(tempPath, path, overwrite: true);
    return path;
}

record Options(GgmlType Model, string Language, string Output, int ChunkSeconds)
{
    public static Options Parse(string[] args)
    {
        var model = GgmlType.Base;
        var language = "pt";
        var output = "transcricao.txt";
        var chunk = 5;

        for (var i = 0; i < args.Length; i += 2)
        {
            if (i + 1 >= args.Length)
                throw new ArgumentException($"Valor ausente para {args[i]}");

            var value = args[i + 1];
            switch (args[i])
            {
                case "--model": model = Enum.Parse<GgmlType>(value, ignoreCase: true); break;
                case "--lang": language = value; break;
                case "--out": output = value; break;
                case "--chunk": chunk = int.Parse(value); break;
                default: throw new ArgumentException($"Argumento desconhecido: {args[i]}");
            }
        }

        if (chunk <= 0)
            throw new ArgumentException("--chunk deve ser maior que zero.");

        return new Options(model, language, output, chunk);
    }
}
