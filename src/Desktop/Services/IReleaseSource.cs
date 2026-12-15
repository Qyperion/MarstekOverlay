namespace MarstekOverlay.Desktop.Services;

public interface IReleaseSource
{
    /// <summary>The latest release that is published: neither a draft nor a pre-release.</summary>
    /// <exception cref="ReleaseLookupException">It could not be found out.</exception>
    Task<PublishedRelease> FindLatestAsync(CancellationToken token);
}
