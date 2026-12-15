using System.Reflection;

namespace MarstekOverlay.Desktop.Services;

/// <summary>What the exe says of itself: the properties of <c>Desktop.csproj</c> that the build writes into the
/// assembly.</summary>
/// <param name="Version"><c>Version</c>, in three numbers.</param>
/// <param name="Author"><c>Authors</c>, which the build hands on as the company.</param>
/// <param name="AuthorPage">The <c>AuthorUrl</c> metadata.</param>
/// <param name="Repository"><c>RepositoryUrl</c>.</param>
public sealed record ProductInfo(Version Version, string Author, string AuthorPage, string Repository)
{
    private const string AuthorPageKey = "AuthorUrl";
    private const string RepositoryKey = "RepositoryUrl";

    public static ProductInfo App { get; } = Of(typeof(ProductInfo).Assembly);

    public static ProductInfo Of(Assembly assembly) => new(
        assembly.GetName().Version is { } version ? new Version(version.Major, version.Minor, version.Build) : new Version(0, 0, 0),
        assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty,
        Metadata(assembly, AuthorPageKey),
        Metadata(assembly, RepositoryKey));

    private static string Metadata(Assembly assembly, string key) =>
        assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(metadata => metadata.Key == key)?.Value ?? string.Empty;
}
