namespace GroqPrReviewer;

/// <summary>Command line arguments, already parsed and defaulted.</summary>
internal sealed class CliOptions
{
    // Open-weight (Apache 2.0) and currently the strongest chat model on Groq.
    // Run --list-models if this one is ever retired, then pass --model.
    public const string DefaultModel = "openai/gpt-oss-120b";

    public ReviewProvider Provider { get; private init; } = ReviewProvider.Groq;
    public bool ShowHelp { get; private init; }
    public bool Staged { get; private init; }
    public bool Check { get; private init; }
    public bool ListModels { get; private init; }
    public string RepoPath { get; private init; } = string.Empty;
    public string Model { get; private init; } = DefaultModel;
    public ReviewLanguage Language { get; private init; } = ReviewLanguage.English;
    public string? LanguageWarning { get; private init; }
    public string? DiffFilePath { get; private init; }

    public static CliOptions Parse(string[] args)
    {
        var showHelp = false;
        var staged = false;
        var check = false;
        var listModels = false;
        var repoPath = Directory.GetCurrentDirectory();
        string? model = null;
        string? provider = null;
        string? keyVariable = null;
        string? languageCode = null;
        string? diffFilePath = null;

        for (var i = 0; i < args.Length; i++)
        {
            // A missing value must never consume --provider and send a local diff to Groq.
            if (args[i] is "--provider" or "--key-env" or "--lang" or "--diff" or "--repo" or "--model" &&
                (i + 1 == args.Length || args[i + 1].StartsWith("--") || string.IsNullOrWhiteSpace(args[i + 1])))
                throw new ArgumentException($"Missing value for {args[i]}.");

            switch (args[i])
            {
                case "--help" or "-h":
                    showHelp = true;
                    break;
                case "--staged":
                    staged = true;
                    break;
                case "--check":
                    check = true;
                    break;
                case "--list-models":
                    listModels = true;
                    break;
                case "--lang":
                    languageCode = args[++i];
                    break;

                case "--provider" when provider is null:
                    provider = args[++i];
                    break;
                case "--key-env" when keyVariable is null:
                    keyVariable = args[++i];
                    break;
                case "--diff":
                    diffFilePath = args[++i];
                    break;
                case "--repo":
                    repoPath = args[++i];
                    break;
                case "--model":
                    model = args[++i];
                    break;
                default:
                    throw new ArgumentException("Unknown or duplicate option. See --help.");
            }
        }

        var selected = ReviewProvider.Parse(provider ?? "groq", keyVariable);
        if (selected != ReviewProvider.Groq && model is null && !showHelp && !check && !listModels)
            throw new ArgumentException("Select a model with --model <id> or discover one with --list-models.");

        var languageRecognized = ReviewLanguage.TryResolve(languageCode ?? "en", out var language);
        var languageWarning = languageCode is not null && !languageRecognized
            ? $"Warning: unrecognised language code '{languageCode}'; using English."
            : null;

        return new CliOptions
        {
            ShowHelp = showHelp,
            Staged = staged,
            Check = check,
            ListModels = listModels,
            RepoPath = repoPath,
            Provider = selected,
            Model = model ?? (selected == ReviewProvider.Groq ? DefaultModel : "(unset)"),
            Language = language,
            LanguageWarning = languageWarning,
            DiffFilePath = diffFilePath,
        };
    }

    public static string UsageText => """
        groq-pr-reviewer-net — code review powered by an open-weight model on Groq.

        Usage:
          groq-pr-reviewer [options]

        Options:
          --staged         Review staged changes (git diff --staged)
          --diff <file>    Review a .diff/.patch file instead of running git
          --repo <path>    Target repository (default: current directory)
          --provider <p>   groq (default), ollama or an OpenAI-compatible base URL
          --key-env <name> Read a custom URL's key from a named *_API_KEY variable
          --model <id>     Required outside Groq for reviews (Groq default: openai/gpt-oss-120b)
          --lang <code>    Review language: en, pt, es, fr, de, ja (default: en)
          --check          Validate the API key setup without calling the API
          --list-models    List the model ids available to your key
          --help, -h       Show this help
        """;
}
