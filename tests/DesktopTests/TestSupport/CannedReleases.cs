using MarstekOverlay.Desktop.Services;

namespace MarstekOverlay.DesktopTests.TestSupport;

/// <summary>Answers a lookup of the latest release as told, without asking GitHub.</summary>
internal sealed class CannedReleases(Func<CancellationToken, Task<PublishedRelease>> answer) : IReleaseSource
{
    public static CannedReleases Latest(Version version) =>
        new(_ => Task.FromResult(new PublishedRelease(version, PageOf(version))));

    public static CannedReleases Failing(ReleaseLookupFailure failure, int? statusCode = null) =>
        new(_ => Task.FromException<PublishedRelease>(new ReleaseLookupException(failure, statusCode)));

    /// <summary>Answers only once the token is cancelled, with the cancellation.</summary>
    public static CannedReleases Silent() => new(async token =>
    {
        await Task.Delay(Timeout.Infinite, token);
        throw new InvalidOperationException("An infinite delay has ended.");
    });

    public static string PageOf(Version version) => $"https://github.com/Qyperion/MarstekOverlay/releases/tag/v{version}";

    public Task<PublishedRelease> FindLatestAsync(CancellationToken token) => answer(token);
}
