using System.Threading.Tasks;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        CommandLineOptions options = CommandLineOptions.Parse(args);
        WhisperTranscriptionService service = new WhisperTranscriptionService();

        await service.RunAsync(options);
    }
}
