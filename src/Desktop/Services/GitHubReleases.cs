using Microsoft.Extensions.Logging;

using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace MarstekOverlay.Desktop.Services;

/// <summary>The releases of the app's repository, read through the REST API of GitHub without signing in. GitHub
/// answers 60 such requests an hour from one address, so it is asked only when the user asks.</summary>
public sealed class GitHubReleases : IReleaseSource, IDisposable
{
    private const string ApiVersionHeader = "X-GitHub-Api-Version";
    private const string ApiVersion = "2022-11-28";
    private const string MediaType = "application/vnd.github+json";
    private const string UserAgentName = "MarstekOverlay";

    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    private readonly HttpClient _http;
    private readonly ProductInfo _product;
    private readonly Uri _latest;
    private readonly ILogger<GitHubReleases> _logger;

    /// <param name="http">Taken over: disposed of along with this.</param>
    public GitHubReleases(HttpClient http, ProductInfo product, ILogger<GitHubReleases> logger)
    {
        _http = http;
        _http.Timeout = LongestWait;
        _product = product;
        _latest = new Uri($"https://api.github.com/repos/{new Uri(product.Repository).AbsolutePath.Trim('/')}/releases/latest");
        _logger = logger;
    }

    public async Task<PublishedRelease> FindLatestAsync(CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, _latest);

        // GitHub refuses a request that does not name the program making it.
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue(UserAgentName, _product.Version.ToString()));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaType));
        request.Headers.Add(ApiVersionHeader, ApiVersion);

        try
        {
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (!response.IsSuccessStatusCode)
                throw Failed(new ReleaseLookupException(ReleaseLookupFailure.Refused, (int)response.StatusCode));

            var answer = await response.Content.ReadFromJsonAsync<LatestRelease>(Json, token);
            if (answer?.TagName is not { } tag || !Version.TryParse(tag.TrimStart('v', 'V'), out var version))
                throw Failed(new ReleaseLookupException(ReleaseLookupFailure.Unreadable));

            _logger.LogInformation("The latest release on GitHub is {Tag}", tag);

            return new PublishedRelease(
                new Version(version.Major, version.Minor, Math.Max(version.Build, 0)),
                $"{_product.Repository.TrimEnd('/')}/releases/tag/{Uri.EscapeDataString(tag)}");
        }
        catch (HttpRequestException failure)
        {
            throw Failed(new ReleaseLookupException(ReleaseLookupFailure.Unreachable, innerException: failure));
        }
        catch (TaskCanceledException failure) when (!token.IsCancellationRequested)
        {
            throw Failed(new ReleaseLookupException(ReleaseLookupFailure.Unreachable, innerException: failure));
        }
        // A sign-in page of a public network answers in its own place, and not with JSON.
        catch (Exception failure) when (failure is JsonException or NotSupportedException)
        {
            throw Failed(new ReleaseLookupException(ReleaseLookupFailure.Unreadable, innerException: failure));
        }
    }

    public void Dispose() => _http.Dispose();

    private ReleaseLookupException Failed(ReleaseLookupException failure)
    {
        _logger.LogWarning(failure.InnerException, "Looking up the latest release at {Address} failed: {Failure}", _latest, failure.Message);

        return failure;
    }

    private sealed record LatestRelease(string? TagName);
}
