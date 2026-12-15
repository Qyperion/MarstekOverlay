using MarstekOverlay.Desktop.Localization;
using MarstekOverlay.Desktop.Services;

namespace MarstekOverlay.Desktop.Presentation;

/// <summary>What the About window says of a check for updates.</summary>
public static class AboutMessages
{
    public static StatusMessage Checking => Info(Strings.About_Checking);

    public static StatusMessage UpToDate => Info(Strings.About_UpToDate);

    public static StatusMessage UpdateAvailable(Version version) => Info(Phrases.Format(Strings.About_UpdateAvailable, version));

    public static StatusMessage CheckFailed(ReleaseLookupException failure) => Error(failure.Failure switch
    {
        ReleaseLookupFailure.Refused => Phrases.Format(Strings.About_CheckRefused, failure.StatusCode),
        ReleaseLookupFailure.Unreadable => Strings.About_CheckUnreadable,
        _ => Strings.About_CheckUnreachable,
    });

    private static StatusMessage Info(string text) => new(text, IsError: false);

    private static StatusMessage Error(string text) => new(text, IsError: true);
}
