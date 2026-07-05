using System.Text.Json;
using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight;

static class CommandLineApp
{
    public static async Task<int> RunAsync(string[] args, TextWriter output, TextWriter error, CancellationToken cancellationToken = default)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help")
        {
            WriteUsage(output);
            return 0;
        }

        if (!string.Equals(args[0], "html", StringComparison.OrdinalIgnoreCase))
        {
            error.WriteLine($"Unknown command: {args[0]}");
            WriteUsage(error);
            return 2;
        }

        ParseResult parseResult = ParseHtmlOptions(args[1..]);

        if (parseResult.Error is not null)
        {
            error.WriteLine(parseResult.Error);
            WriteUsage(error);
            return 2;
        }

        try
        {
            DocfxHtmlHighlighter highlighter = new();
            HighlightReport report = await highlighter.HighlightAsync(parseResult.Options!, cancellationToken);

            if (!string.IsNullOrWhiteSpace(parseResult.Options!.ReportPath))
                await WriteReportAsync(parseResult.Options.ReportPath, report, cancellationToken);

            output.WriteLine($"Processed {report.BlocksProcessed} C# block(s) in {report.FilesProcessed} file(s).");
            output.WriteLine($"Changed {report.FilesChanged} file(s); skipped {report.BlocksSkipped} block(s); failed {report.BlocksFailed} block(s).");

            if (parseResult.Options.FailOnWarning && report.HasWarnings)
                return 1;

            return report.BlocksFailed == 0 ? 0 : 1;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error.WriteLine(ex.Message);
            return 1;
        }
    }

    static ParseResult ParseHtmlOptions(string[] args)
    {
        Dictionary<string, List<string>> values = new(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];

            if (!arg.StartsWith("--", StringComparison.Ordinal))
                return ParseResult.Failure($"Unexpected argument: {arg}");

            string name = arg[2..];
            string value = "true";

            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                value = args[++i];

            if (!values.TryGetValue(name, out List<string>? list))
            {
                list = [];
                values.Add(name, list);
            }

            list.Add(value);
        }

        string? site = GetSingle(values, "site");
        string? project = GetSingle(values, "project");

        if (string.IsNullOrWhiteSpace(site))
            return ParseResult.Failure("--site is required.");

        if (string.IsNullOrWhiteSpace(project))
            return ParseResult.Failure("--project is required.");

        if (!TryParseEnum(values, "css-mode", CssMode.Inject, out CssMode cssMode, out string? cssModeError))
            return ParseResult.Failure(cssModeError!);

        if (!TryParseEnum(values, "theme", HighlightTheme.Auto, out HighlightTheme theme, out string? themeError))
            return ParseResult.Failure(themeError!);

        if (!TryParseBool(values, "fail-on-warning", false, out bool failOnWarning, out string? boolError))
            return ParseResult.Failure(boolError!);

        IReadOnlyList<string> includes = values.TryGetValue("include", out List<string>? includeValues)
            ? includeValues.Where(value => !string.IsNullOrWhiteSpace(value)).ToArray()
            : HighlightOptions.DefaultIncludePatterns;

        HighlightOptions options = new()
        {
            SitePath = site,
            ProjectPath = project,
            IncludePatterns = includes,
            CssMode = cssMode,
            Theme = theme,
            XrefMapPath = GetSingle(values, "xrefmap"),
            ReportPath = GetSingle(values, "report"),
            FailOnWarning = failOnWarning
        };

        return ParseResult.Success(options);
    }

    static string? GetSingle(Dictionary<string, List<string>> values, string name) =>
        values.TryGetValue(name, out List<string>? list) ? list.LastOrDefault() : null;

    static bool TryParseEnum<TEnum>(
        Dictionary<string, List<string>> values,
        string name,
        TEnum defaultValue,
        out TEnum value,
        out string? error)
        where TEnum : struct
    {
        string? rawValue = GetSingle(values, name);

        if (string.IsNullOrWhiteSpace(rawValue))
        {
            value = defaultValue;
            error = null;
            return true;
        }

        if (Enum.TryParse(rawValue.Replace("-", "", StringComparison.Ordinal), ignoreCase: true, out value))
        {
            error = null;
            return true;
        }

        error = $"Invalid --{name} value: {rawValue}";
        return false;
    }

    static bool TryParseBool(
        Dictionary<string, List<string>> values,
        string name,
        bool defaultValue,
        out bool value,
        out string? error)
    {
        string? rawValue = GetSingle(values, name);

        if (string.IsNullOrWhiteSpace(rawValue))
        {
            value = defaultValue;
            error = null;
            return true;
        }

        if (bool.TryParse(rawValue, out value))
        {
            error = null;
            return true;
        }

        error = $"Invalid --{name} value: {rawValue}";
        return false;
    }

    static async Task WriteReportAsync(string reportPath, HighlightReport report, CancellationToken cancellationToken)
    {
        string fullPath = Path.GetFullPath(reportPath);
        string? directory = Path.GetDirectoryName(fullPath);

        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        JsonSerializerOptions options = new()
        {
            WriteIndented = true
        };

        await File.WriteAllTextAsync(fullPath, JsonSerializer.Serialize(report, options), cancellationToken);
    }

    static void WriteUsage(TextWriter writer)
    {
        writer.WriteLine("Usage:");
        writer.WriteLine("  docfx-roslyn-highlight html --site <docs/_site> --project <project.csproj> [options]");
        writer.WriteLine();
        writer.WriteLine("Options:");
        writer.WriteLine("  --include <glob>          HTML glob. Can be repeated. Default: **/*.html");
        writer.WriteLine("  --css-mode <mode>         inject or external. Default: inject");
        writer.WriteLine("  --theme <theme>           auto, light, or dark. Default: auto");
        writer.WriteLine("  --xrefmap <path>          Optional DocFX xrefmap.yml path. Default: <site>/xrefmap.yml when present");
        writer.WriteLine("  --report <path>           Optional JSON diagnostics report path.");
        writer.WriteLine("  --fail-on-warning <bool>  Return non-zero when warnings are produced. Default: false");
    }
}
