using Microsoft.Extensions.Logging;

using System.ComponentModel;
using System.Diagnostics;

namespace MarstekOverlay.Desktop.Services;

/// <summary>The browser the user chose in Windows, reached through the shell as a click on a link would.</summary>
public sealed class DefaultBrowser(ILogger<DefaultBrowser> logger) : IBrowser
{
    public bool TryOpen(string address)
    {
        try
        {
            // The shell hands the address to a browser that is already running, and then there is no process.
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();

            return true;
        }
        catch (Win32Exception failure)
        {
            logger.LogWarning(failure, "The browser did not open {Address}", address);

            return false;
        }
    }
}
