using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using MarstekOverlay.Desktop.Presentation;
using MarstekOverlay.Desktop.Services;

namespace MarstekOverlay.Desktop.ViewModels;

public sealed partial class AboutViewModel(IBrowser browser, IReleaseSource releases) : ObservableObject, IDisposable
{
    private readonly CancellationTokenSource _closing = new();

    public string Version => ProductInfo.App.Version.ToString();

    public string Author => ProductInfo.App.Author;

    public string Repository => ProductInfo.App.Repository;

    /// <summary>Whether the latest click on a link reached no browser.</summary>
    [ObservableProperty]
    public partial bool IsBrowserUnreached { get; private set; }

    /// <summary>How the latest check for updates went; nothing until one is made.</summary>
    [ObservableProperty]
    public partial StatusMessage? UpdateStatus { get; private set; }

    /// <summary>The page of a release newer than this copy, once a check has found one.</summary>
    [ObservableProperty]
    public partial string? NewerRelease { get; private set; }

    public void Dispose()
    {
        _closing.Cancel();
        _closing.Dispose();
    }

    [RelayCommand]
    private void OpenAuthor() => Open(ProductInfo.App.AuthorPage);

    [RelayCommand]
    private void OpenRepository() => Open(Repository);

    [RelayCommand]
    private void OpenNewerRelease()
    {
        if (NewerRelease is { } page)
            Open(page);
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        (UpdateStatus, NewerRelease) = (AboutMessages.Checking, null);

        try
        {
            var latest = await releases.FindLatestAsync(_closing.Token);

            (UpdateStatus, NewerRelease) = latest.Version > ProductInfo.App.Version
                ? (AboutMessages.UpdateAvailable(latest.Version), latest.Page)
                : (AboutMessages.UpToDate, null);
        }
        catch (ReleaseLookupException failure)
        {
            UpdateStatus = AboutMessages.CheckFailed(failure);
        }
        catch (OperationCanceledException) when (_closing.IsCancellationRequested)
        {
        }
    }

    private void Open(string address) => IsBrowserUnreached = !browser.TryOpen(address);
}
