using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using NAudio.Wave;
using Whisper.net;
using Whisper.net.Ggml;

internal sealed class WhisperTranscriptionService
{
    private const int SampleRate = 16000;

    public async Task RunAsync(CommandLineOptions options)
    {
        string modelPath = await EnsureModelAsync(options.Model);

        using WhisperFactory factory = WhisperFactory.FromPath(modelPath);
        await using WhisperProcessor processor = factory.CreateBuilder()
            .WithLanguage(options.Language)
            .Build();

        Channel<float[]> chunks = Channel.CreateUnbounded<float[]>();
        int samplesPerChunk = SampleRate * options.ChunkSeconds;
        List<float> buffer = new List<float>(samplesPerChunk);

        using WaveIn waveIn = new WaveIn
        {
            WaveFormat = new WaveFormat(SampleRate, 16, 1),
            BufferMilliseconds = 100
        };

        waveIn.DataAvailable += (_, eventArgs) =>
        {
            for (int index = 0; index + 1 < eventArgs.BytesRecorded; index += 2)
            {
                buffer.Add(BitConverter.ToInt16(eventArgs.Buffer, index) / 32768f);
            }

            if (buffer.Count >= samplesPerChunk)
            {
                chunks.Writer.TryWrite(buffer.ToArray());
                buffer.Clear();
            }
        };

        waveIn.RecordingStopped += (_, _) =>
        {
            if (buffer.Count > 0)
            {
                chunks.Writer.TryWrite(buffer.ToArray());
            }

            chunks.Writer.TryComplete();
        };

        string outputPath = Path.GetFullPath(options.Output);
        await using StreamWriter writer = new StreamWriter(outputPath, append: true)
        {
            AutoFlush = true
        };

        Task transcription = Task.Run(async () =>
        {
            await foreach (float[] samples in chunks.Reader.ReadAllAsync())
            {
                await foreach (SegmentData segment in processor.ProcessAsync(samples))
                {
                    string text = segment.Text.Trim();
                    if (text.Length == 0)
                    {
                        continue;
                    }

                    string line = $"[{DateTime.Now:HH:mm:ss}] {text}";
                    Console.WriteLine(line);
                    await writer.WriteLineAsync(line);
                }
            }
        });

        TaskCompletionSource stopRequested = new TaskCompletionSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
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
    }

    private static async Task<string> EnsureModelAsync(GgmlType type)
    {
        string modelsDirectory = Path.Combine(AppContext.BaseDirectory, "models");
        string modelPath = Path.Combine(
            modelsDirectory,
            $"ggml-{type.ToString().ToLowerInvariant()}.bin");

        if (File.Exists(modelPath))
        {
            return modelPath;
        }

        Directory.CreateDirectory(modelsDirectory);
        Console.WriteLine($"Baixando modelo {type}...");

        string temporaryPath = modelPath + ".tmp";
        await using (Stream model = await WhisperGgmlDownloader.Default.GetGgmlModelAsync(type))
        await using (FileStream file = File.Create(temporaryPath))
        {
            await model.CopyToAsync(file);
        }

        File.Move(temporaryPath, modelPath, overwrite: true);
        return modelPath;
    }
}
