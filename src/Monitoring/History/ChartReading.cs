using MarstekOverlay.LocalApi.Models;

namespace MarstekOverlay.Monitoring.History;

/// <summary>What the chart shows at one moment; a line that has nothing there is left out.</summary>
/// <param name="LoadMax">The highest of the samples the point of the load line stands for; the same as
/// <paramref name="Load"/> where the point is a single sample.</param>
/// <param name="BatteryPower">Positive while charging.</param>
/// <param name="TemperatureCelsius">Where the line passes between two readings, which stand minutes apart.</param>
/// <param name="GridPower">At the grid port: positive while feeding the grid, negative while drawing from it.</param>
public readonly record struct ChartReading(
    DateTimeOffset At,
    Power? Load,
    Power? LoadMax,
    double? SocPercent,
    Power? BatteryPower,
    bool IsOnBattery,
    double? TemperatureCelsius = null,
    Power? GridPower = null);
