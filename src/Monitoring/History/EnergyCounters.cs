using MarstekOverlay.LocalApi.Models;

namespace MarstekOverlay.Monitoring.History;

/// <summary>Where the station's energy counters stood in one answer. They count on while the app is not
/// watching, so the energy of a period holds the time between the samples as well.</summary>
public readonly record struct EnergyCounters(Energy? FromGrid, Energy? ToGrid, Energy? Load, Energy? Solar)
{
    /// <summary>A counter that stands at zero is left unknown: it has never moved and tells nothing, and some never
    /// will — Venus E 3.0 leaves its load counter at zero while the load is on the backup output.</summary>
    public static EnergyCounters Of(EnergySystemStatus status) => new(
        Moved(status.TotalGridInputEnergy),
        Moved(status.TotalGridOutputEnergy),
        Moved(status.TotalLoadEnergy),
        Moved(status.TotalPvEnergy));

    private static Energy? Moved(Energy? counter) => counter is { WattHours: 0 } ? null : counter;
}
