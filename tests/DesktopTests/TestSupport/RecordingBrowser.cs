using MarstekOverlay.Desktop.Services;

namespace MarstekOverlay.DesktopTests.TestSupport;

/// <summary>Opens nothing, notes the addresses it was given and answers as told.</summary>
internal sealed class RecordingBrowser : IBrowser
{
    public List<string> Opened { get; } = [];

    public bool IsReachable { get; set; } = true;

    public bool TryOpen(string address)
    {
        Opened.Add(address);

        return IsReachable;
    }
}
