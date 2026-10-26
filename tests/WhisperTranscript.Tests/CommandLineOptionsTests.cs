using System;
using Whisper.net.Ggml;

namespace WhisperTranscript.Tests;

public class CommandLineOptionsTests
{
    [Fact]
    public void Parse_WithoutArguments_UsesDefaults()
    {
        global::CommandLineOptions options = global::CommandLineOptions.Parse(Array.Empty<string>());

        Assert.Equal(GgmlType.Base, options.Model);
        Assert.Equal("pt", options.Language);
        Assert.Equal("transcricao.txt", options.Output);
        Assert.Equal(5, options.ChunkSeconds);
    }

    [Fact]
    public void Parse_WithArguments_UsesProvidedValues()
    {
        string[] arguments = new string[]
        {
            "--model", "medium",
            "--lang", "auto",
            "--out", "saida.txt",
            "--chunk", "10"
        };

        global::CommandLineOptions options = global::CommandLineOptions.Parse(arguments);

        Assert.Equal(GgmlType.Medium, options.Model);
        Assert.Equal("auto", options.Language);
        Assert.Equal("saida.txt", options.Output);
        Assert.Equal(10, options.ChunkSeconds);
    }

    [Fact]
    public void Parse_WithoutValue_ThrowsArgumentException()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => global::CommandLineOptions.Parse(new string[] { "--lang" }));

        Assert.Contains("Valor ausente", exception.Message);
    }

    [Fact]
    public void Parse_WithUnknownOption_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => global::CommandLineOptions.Parse(new string[] { "--unknown", "valor" }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Parse_WithNonPositiveChunk_ThrowsArgumentException(int chunk)
    {
        string[] arguments = new string[] { "--chunk", chunk.ToString() };

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => global::CommandLineOptions.Parse(arguments));

        Assert.Equal("--chunk deve ser maior que zero.", exception.Message);
    }
}
