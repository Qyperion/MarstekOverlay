namespace MarstekOverlay.Desktop.Services;

public interface IBrowser
{
    /// <returns>Whether Windows took the address; why it did not is in the log.</returns>
    bool TryOpen(string address);
}
