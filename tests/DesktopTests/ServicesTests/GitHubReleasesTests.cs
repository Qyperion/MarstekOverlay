using FluentAssertions;

using MarstekOverlay.Desktop.Services;
using MarstekOverlay.DesktopTests.TestSupport;

using Microsoft.Extensions.Logging.Abstractions;

using System.Net;
using System.Text;

using Xunit;

namespace MarstekOverlay.DesktopTests.ServicesTests;

public sealed class GitHubReleasesTests
{
    private const string Repository = "https://github.com/Qyperion/MarstekOverlay";

    [Fact]
    public async Task FindLatestAsync_ReleasePublished_ReadsItsVersionFromTheTag()
    {
        // Arrange
        var handler = Answering(HttpStatusCode.OK, """{ "tag_name": "v1.2.0", "draft": false, "prerelease": false }""");
        using var releases = Releases(handler);

        // Act
        var latest = await releases.FindLatestAsync(CancellationToken.None);

        // Assert
        latest.Should().Be(new PublishedRelease(new Version(1, 2, 0), $"{Repository}/releases/tag/v1.2.0"));
    }

    [Fact]
    public async Task FindLatestAsync_AnyRelease_AsksTheApiOfTheRepositoryAndNamesTheApp()
    {
        // Arrange
        var handler = Answering(HttpStatusCode.OK, """{ "tag_name": "v1.2.0" }""");
        using var releases = Releases(handler);

        // Act
        await releases.FindLatestAsync(CancellationToken.None);

        // Assert
        var request = handler.Requests.Should().ContainSingle().Subject;
        request.RequestUri.Should().Be(new Uri("https://api.github.com/repos/Qyperion/MarstekOverlay/releases/latest"));
        request.Headers.UserAgent.ToString().Should().Be($"MarstekOverlay/{ProductInfo.App.Version}");
        request.Headers.Accept.ToString().Should().Be("application/vnd.github+json");
    }

    [Fact]
    public async Task FindLatestAsync_TagOfTwoNumbers_TakesTheThirdAsZero()
    {
        // Arrange
        using var releases = Releases(Answering(HttpStatusCode.OK, """{ "tag_name": "v2.1" }"""));

        // Act
        var latest = await releases.FindLatestAsync(CancellationToken.None);

        // Assert
        latest.Version.Should().Be(new Version(2, 1, 0));
    }

    [Fact]
    public async Task FindLatestAsync_RequestRefused_TellsTheStatus()
    {
        // Arrange
        using var releases = Releases(Answering(HttpStatusCode.Forbidden, """{ "message": "API rate limit exceeded" }"""));

        // Act
        var find = () => releases.FindLatestAsync(CancellationToken.None);

        // Assert
        var failure = (await find.Should().ThrowAsync<ReleaseLookupException>()).Which;
        (failure.Failure, failure.StatusCode).Should().Be((ReleaseLookupFailure.Refused, 403));
    }

    [Theory]
    [InlineData("""{ "tag_name": "nightly" }""", "application/json")]
    [InlineData("""{ "name": "Marstek Overlay" }""", "application/json")]
    [InlineData("<html><body>Sign in to the network</body></html>", "text/html")]
    public async Task FindLatestAsync_AnswerWithoutAVersion_IsUnreadable(string body, string mediaType)
    {
        // Arrange
        using var releases = Releases(Answering(HttpStatusCode.OK, body, mediaType));

        // Act
        var find = () => releases.FindLatestAsync(CancellationToken.None);

        // Assert
        (await find.Should().ThrowAsync<ReleaseLookupException>()).Which.Failure.Should().Be(ReleaseLookupFailure.Unreadable);
    }

    [Fact]
    public async Task FindLatestAsync_NoConnection_IsUnreachable()
    {
        // Arrange
        using var releases = Releases(new CannedHttpHandler(() => throw new HttpRequestException("No such host is known.")));

        // Act
        var find = () => releases.FindLatestAsync(CancellationToken.None);

        // Assert
        (await find.Should().ThrowAsync<ReleaseLookupException>()).Which.Failure.Should().Be(ReleaseLookupFailure.Unreachable);
    }

    [Fact]
    public async Task FindLatestAsync_NoAnswerInTime_IsUnreachable()
    {
        // Arrange
        using var releases = Releases(new CannedHttpHandler(() => throw new TaskCanceledException("Timed out.", new TimeoutException())));

        // Act
        var find = () => releases.FindLatestAsync(CancellationToken.None);

        // Assert
        (await find.Should().ThrowAsync<ReleaseLookupException>()).Which.Failure.Should().Be(ReleaseLookupFailure.Unreachable);
    }

    [Fact]
    public async Task FindLatestAsync_Cancelled_IsCancelledRatherThanFailed()
    {
        // Arrange
        using var releases = Releases(Answering(HttpStatusCode.OK, """{ "tag_name": "v1.2.0" }"""));
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        // Act
        var find = () => releases.FindLatestAsync(cancelled.Token);

        // Assert
        await find.Should().ThrowAsync<OperationCanceledException>();
    }

    private static CannedHttpHandler Answering(HttpStatusCode status, string body, string mediaType = "application/json") =>
        new(() => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) });

    private static GitHubReleases Releases(CannedHttpHandler handler) =>
        new(new HttpClient(handler), ProductInfo.App with { Repository = Repository }, NullLogger<GitHubReleases>.Instance);
}
