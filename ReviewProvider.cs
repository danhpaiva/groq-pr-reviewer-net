namespace GroqPrReviewer;

internal sealed record ReviewProvider(string Name, Uri BaseUrl, string? KeyVariable)
{
    public static readonly ReviewProvider Groq = new("Groq", new("https://api.groq.com/openai/v1/"), null);
    private static readonly ReviewProvider Ollama = new("Ollama", new("http://localhost:11434/v1/"), null);

    public static ReviewProvider Parse(string provider, string? keyVariable)
    {
        if (provider is "groq" or "ollama")
        {
            if (keyVariable is not null)
                throw new ArgumentException("--key-env only applies to a custom URL.");
            return provider == "groq" ? Groq : Ollama;
        }

        if (!Uri.TryCreate(provider, UriKind.Absolute, out var uri) ||
            !uri.IsWellFormedOriginalString() || uri.UserInfo.Length != 0 || provider.Contains("://@") ||
            uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            !(uri.Scheme == "https" || (uri.Scheme == "http" && uri.IsLoopback)))
            throw new ArgumentException("Use --provider groq, ollama or an HTTPS API base URL (HTTP only on loopback).");

        if (keyVariable is not null &&
            (!keyVariable.EndsWith("_API_KEY", StringComparison.Ordinal) ||
             keyVariable.Equals("GROQ_API_KEY", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Choose a separate *_API_KEY environment variable for this endpoint.");

        return new ReviewProvider(uri.Authority, new Uri(uri.AbsoluteUri.TrimEnd('/') + "/"), keyVariable);
    }

    public (string? Key, string Source) LoadKey()
    {
        if (this == Groq)
            return ApiKeyLoader.Load();

        if (KeyVariable is null)
            return (null, "none");

        var key = Environment.GetEnvironmentVariable(KeyVariable);
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("The environment variable selected by --key-env is empty or unset.");

        return (key.Trim(), KeyVariable);
    }
}
