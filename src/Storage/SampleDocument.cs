using LiteDB;

using MarstekOverlay.LocalApi.Models;
using MarstekOverlay.Monitoring.History;
using MarstekOverlay.Monitoring.Supply;

namespace MarstekOverlay.Storage;

/// <summary>A <see cref="StationSample"/> the way it is stored. The moment it was taken is its key: no two
/// samples share one, and the key is the only index a search by time needs.</summary>
internal sealed class SampleDocument
{
    [BsonId]
    public DateTime AtUtc { get; set; }

    public double? SocPercent { get; set; }
    public double? BatteryWatts { get; set; }
    public double? BackupOutputWatts { get; set; }
    public PowerSource Source { get; set; }

    // Not in the samples of a file written before these were kept, which read them as unknown.
    public double? TemperatureCelsius { get; set; }
    public double? GridWatts { get; set; }
    public double? GridInputWattHours { get; set; }
    public double? GridOutputWattHours { get; set; }
    public double? LoadWattHours { get; set; }
    public double? SolarWattHours { get; set; }

    public static SampleDocument From(StationSample sample) => new()
    {
        AtUtc = sample.At.UtcDateTime,
        SocPercent = sample.SocPercent,
        BatteryWatts = sample.BatteryPower?.Watts,
        BackupOutputWatts = sample.BackupOutputPower?.Watts,
        Source = sample.Source,
        TemperatureCelsius = sample.TemperatureCelsius,
        GridWatts = sample.GridPower?.Watts,
        GridInputWattHours = sample.Counters.FromGrid?.WattHours,
        GridOutputWattHours = sample.Counters.ToGrid?.WattHours,
        LoadWattHours = sample.Counters.Load?.WattHours,
        SolarWattHours = sample.Counters.Solar?.WattHours,
    };

    public StationSample ToSample() => new(
        AtUtc.AsUtcMoment,
        SocPercent,
        PowerOf(BatteryWatts),
        PowerOf(BackupOutputWatts),
        Source,
        TemperatureCelsius,
        PowerOf(GridWatts),
        new EnergyCounters(EnergyOf(GridInputWattHours), EnergyOf(GridOutputWattHours), EnergyOf(LoadWattHours), EnergyOf(SolarWattHours)));

    private static Power? PowerOf(double? watts) => watts is { } known ? new Power(known) : null;

    private static Energy? EnergyOf(double? wattHours) => wattHours is { } known ? new Energy(known) : null;
}
