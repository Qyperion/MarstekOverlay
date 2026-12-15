namespace MarstekOverlay.Desktop.Services;

/// <param name="Version">In three numbers, as <see cref="ProductInfo.Version"/> is.</param>
/// <param name="Page">Where the release can be downloaded.</param>
public sealed record PublishedRelease(Version Version, string Page);
