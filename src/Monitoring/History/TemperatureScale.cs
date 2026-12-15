namespace MarstekOverlay.Monitoring.History;

/// <summary>The scale the battery temperature is drawn in: just what it passed through over the period, between
/// round values with some room beyond the readings. Never closer than <see cref="NarrowestSpanCelsius"/>: a
/// battery that keeps the temperature of its room would otherwise have every tenth of a degree drawn as a climb.</summary>
public readonly record struct TemperatureScale(double FloorCelsius, double CeilingCelsius)
{
    internal const double NarrowestSpanCelsius = 10;

    /// <summary>What a battery indoors keeps to, for a chart that has nothing to fit the scale to.</summary>
    public static readonly TemperatureScale Indoors = new(20, 30);

    private const double StepCelsius = 5;
    private const double RoomCelsius = 1;

    /// <returns><see cref="Indoors"/> when there is nothing to fit the scale to.</returns>
    public static TemperatureScale Around(IReadOnlyCollection<double> celsius)
    {
        if (celsius.Count == 0)
            return Indoors;

        var (lowest, highest) = (celsius.Min(), celsius.Max());
        var floor = Math.Floor((lowest - RoomCelsius) / StepCelsius) * StepCelsius;
        var ceiling = Math.Ceiling((highest + RoomCelsius) / StepCelsius) * StepCelsius;

        // The scale grows a step at a time on the side the readings are nearer to, which brings them to its middle.
        while (ceiling - floor < NarrowestSpanCelsius)
        {
            if (highest - floor > ceiling - lowest)
                ceiling += StepCelsius;
            else
                floor -= StepCelsius;
        }

        return new TemperatureScale(floor, ceiling);
    }
}
