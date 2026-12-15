using MarstekOverlay.LocalApi.Models;
using MarstekOverlay.Monitoring.Supply;

namespace MarstekOverlay.Monitoring.History;

/// <summary>What one poll told about the station, kept for the charts.</summary>
/// <param name="SocPercent">The charge, finer than the whole percents the station reports wherever the battery's
/// own count of what it holds is known.</param>
/// <param name="BatteryPower">Positive while charging; as <see cref="PowerSourceRule.BatteryPower"/> works it
/// out, so the grid passed through to the backup output does not count as the battery's.</param>
/// <param name="TemperatureCelsius">The battery's, only in the sample taken with a new answer about the battery:
/// that is read in the slow cycle, minutes apart, and a sample in between has nothing new to tell of it.</param>
/// <param name="GridPower">At the grid port: positive while the station feeds the grid, negative while it draws
/// from it.</param>
public sealed record StationSample(
    DateTimeOffset At,
    double? SocPercent,
    Power? BatteryPower,
    Power? BackupOutputPower,
    PowerSource Source,
    double? TemperatureCelsius = null,
    Power? GridPower = null,
    EnergyCounters Counters = default);
