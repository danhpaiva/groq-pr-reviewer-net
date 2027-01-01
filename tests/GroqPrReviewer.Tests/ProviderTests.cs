using System.Net;
using GroqPrReviewer;

namespace GroqPrReviewer.Tests;

public class ProviderTests
{
    [Theory]
    [InlineData(null, "https://api.groq.com/openai/v1/", "groq-test")]
    [InlineData("ollama", "http://localhost:11434/v1/", null)]
    [InlineData("https://example.org/proxy/v1", "https://example.org/proxy/v1/", "custom-test")]
    [InlineData("http://127.0.0.1:8080/v1/", "http://127.0.0.1:8080/v1/", null)]
    public async Task Listing_and_review_use_the_same_provider(string? value, string expected, string? key)
    {
        var options = CliOptions.Parse(value is null ? [] : ["--provider", value, "--model", "local"]);
        var capture = new Capture();
        using var client = new GroqClient(options.Provider, key, capture);

        Assert.Equal(new[] { "a", "b" }, await client.ListModelIdsAsync());
        Assert.Equal("ok", await client.ReviewAsync(options.Model, "+text", options.Language));
        Assert.Equal(new[] { "GET " + expected + "models", "POST " + expected + "chat/completions" }, capture.Requests);
        Assert.All(capture.Auth, auth => Assert.Equal(key is null ? null : $"Bearer {key}", auth));
    }

    [Theory]
    [InlineData("--provider ollama --check")]
    [InlineData("--provider http://localhost:8000/v1 --list-models")]
    public void Local_providers_skip_Groq_key_lookup(string args)
    {
        var provider = CliOptions.Parse(args.Split(' ')).Provider;
        Assert.Equal((null, "none"), provider.LoadKey());
    }

    [Fact]
    public void Custom_key_is_explicitly_named()
    {
        var options = CliOptions.Parse(["--provider", "https://example.org/api", "--key-env", "OTHER_API_KEY", "--check"]);
        Assert.Equal("OTHER_API_KEY", options.Provider.KeyVariable);
    }

    [Theory]
    [InlineData("--provider")]
    [InlineData("--provider ollama")]
    [InlineData("--provider ollama --key-env OTHER_API_KEY --check")]
    [InlineData("--provider https://example.org --key-env GROQ_API_KEY --check")]
    [InlineData("--provider ollama --provider groq --check")]
    [InlineData("--model --provider ollama")]
    [InlineData("--provder ollama")]
    [InlineData("--provider http://example.org/v1 --check")]
    [InlineData("--provider https://@example.org/v1 --check")]
    [InlineData("--provider https://example.org/v1?x=y --check")]
    [InlineData("--provider https://example.org/v1#fragment --check")]
    public void Invalid_input_fails_before_reading_a_diff(string args)
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(args.Split(' ')));
    }

    private sealed class Capture : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];
        public List<string?> Auth { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests.Add($"{request.Method} {request.RequestUri}");
            Auth.Add(request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(request.Method == HttpMethod.Get
                    ? """{"data":[{"id":"b"},{"id":"a"}]}"""
                    : """{"choices":[{"message":{"content":"ok"}}]}""")
            });
        }
    }
}
