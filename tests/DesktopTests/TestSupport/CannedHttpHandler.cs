namespace MarstekOverlay.DesktopTests.TestSupport;

/// <summary>Answers every request as told, without a network, and keeps the requests.</summary>
internal sealed class CannedHttpHandler(Func<HttpResponseMessage> answer) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requests.Add(request);

        return Task.FromResult(answer());
    }
}
