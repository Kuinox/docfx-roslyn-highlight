namespace Docfx.RoslynHighlight;

class Program
{
    static async Task<int> Main(string[] args) =>
        await CommandLineApp.RunAsync(args, Console.Out, Console.Error);
}
