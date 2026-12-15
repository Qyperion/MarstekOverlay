using FluentAssertions;

using MarstekOverlay.Desktop.Presentation;
using MarstekOverlay.Desktop.Services;
using MarstekOverlay.Desktop.ViewModels;
using MarstekOverlay.DesktopTests.TestSupport;

using System.Globalization;

using Xunit;

namespace MarstekOverlay.DesktopTests.ViewModelsTests;

public sealed class AboutViewModelTests : LocalizedTests
{
    private const string Repository = "https://github.com/Qyperion/MarstekOverlay";

    private static readonly Version ThisVersion = ProductInfo.App.Version;
    private static readonly Version NextVersion = new(ThisVersion.Major, ThisVersion.Minor + 1, 0);

    private readonly RecordingBrowser _browser = new();

    [Fact]
    public void Constructor_TheApp_NamesItsAuthorRepositoryAndVersion()
    {
        // Act
        using var about = About(CannedReleases.Latest(ThisVersion));

        // Assert
        (about.Author, about.Repository).Should().Be(("Qyperion", Repository));
        about.Version.Should().MatchRegex(@"^\d+\.\d+\.\d+$");
    }

    [Fact]
    public void OpenLinks_BrowserOpens_TakesItToTheAuthorAndTheRepository()
    {
        // Arrange
        using var about = About(CannedReleases.Latest(ThisVersion));

        // Act
        about.OpenAuthorCommand.Execute(null);
        about.OpenRepositoryCommand.Execute(null);

        // Assert
        _browser.Opened.Should().Equal("https://github.com/Qyperion", Repository);
        about.IsBrowserUnreached.Should().BeFalse();
    }

    [Fact]
    public void OpenRepository_BrowserDoesNotOpen_SaysSoUntilItDoes()
    {
        // Arrange
        using var about = About(CannedReleases.Latest(ThisVersion));
        _browser.IsReachable = false;
        about.OpenRepositoryCommand.Execute(null);
        var unreached = about.IsBrowserUnreached;

        // Act
        _browser.IsReachable = true;
        about.OpenRepositoryCommand.Execute(null);

        // Assert
        (unreached, about.IsBrowserUnreached).Should().Be((true, false));
    }

    [Theory]
    [InlineData(English)]
    [InlineData(Ukrainian)]
    public async Task CheckForUpdates_NewerRelease_NamesItAndOffersItsPage(string language)
    {
        // Arrange
        Speak(language);
        using var about = About(CannedReleases.Latest(NextVersion));

        // Act
        await about.CheckForUpdatesCommand.ExecuteAsync(null);
        about.OpenNewerReleaseCommand.Execute(null);

        // Assert
        about.UpdateStatus.Should().Be(new StatusMessage(string.Format(CultureInfo.InvariantCulture, Translated("Version {0} is out."), NextVersion), IsError: false));
        about.NewerRelease.Should().Be(CannedReleases.PageOf(NextVersion));
        _browser.Opened.Should().Equal(CannedReleases.PageOf(NextVersion));
    }

    [Theory]
    [InlineData(English)]
    [InlineData(Ukrainian)]
    public async Task CheckForUpdates_ThisVersionIsTheLatest_SaysSo(string language)
    {
        // Arrange
        Speak(language);
        using var about = About(CannedReleases.Latest(ThisVersion));

        // Act
        await about.CheckForUpdatesCommand.ExecuteAsync(null);

        // Assert
        about.UpdateStatus.Should().Be(new StatusMessage(Translated("You have the latest version."), IsError: false));
        about.NewerRelease.Should().BeNull();
    }

    [Fact]
    public async Task CheckForUpdates_LatestFoundBeforeNowRefused_ForgetsTheReleaseAndSaysWhy()
    {
        // Arrange
        var releases = CannedReleases.Latest(NextVersion);
        using var about = new AboutViewModel(_browser, new CannedReleases(token => releases.FindLatestAsync(token)));
        await about.CheckForUpdatesCommand.ExecuteAsync(null);
        releases = CannedReleases.Failing(ReleaseLookupFailure.Refused, statusCode: 403);

        // Act
        await about.CheckForUpdatesCommand.ExecuteAsync(null);

        // Assert
        about.UpdateStatus.Should().Be(new StatusMessage("GitHub refused the request (HTTP 403). Try again later.", IsError: true));
        about.NewerRelease.Should().BeNull();
    }

    [Theory]
    [InlineData(ReleaseLookupFailure.Unreachable, "GitHub did not answer. Check the internet connection and try again.")]
    [InlineData(ReleaseLookupFailure.Unreadable, "The answer of GitHub could not be read.")]
    public async Task CheckForUpdates_LookupFails_SaysWhy(ReleaseLookupFailure failure, string expected)
    {
        // Arrange
        using var about = About(CannedReleases.Failing(failure));

        // Act
        await about.CheckForUpdatesCommand.ExecuteAsync(null);

        // Assert
        about.UpdateStatus.Should().Be(new StatusMessage(expected, IsError: true));
    }

    [Fact]
    public async Task CheckForUpdates_WindowClosedMeanwhile_EndsQuietly()
    {
        // Arrange
        var about = About(CannedReleases.Silent());
        var check = about.CheckForUpdatesCommand.ExecuteAsync(null);

        // Act
        about.Dispose();

        // Assert
        var ending = () => check;
        await ending.Should().NotThrowAsync();
    }

    private AboutViewModel About(IReleaseSource releases) => new(_browser, releases);
}
