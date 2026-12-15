using MarstekOverlay.LocalApi.Models;

namespace MarstekOverlay.Monitoring.History;

/// <summary>What the station's energy counters went up by over a period: from the first sample of the period to
/// its last, the time the app did not watch included, since the station counts on meanwhile.</summary>
/// <param name="FromGrid">Nothing where the counter was read fewer than twice, as for every other counter.</param>
public sealed record EnergyTotals(Energy? FromGrid, Energy? ToGrid, Energy? Load, Energy? Solar)
{
    /// <param name="samples">Oldest first.</param>
    /// <returns>Nothing where no counter was read twice.</returns>
    public static EnergyTotals? Over(IReadOnlyList<StationSample> samples)
    {
        var totals = new EnergyTotals(
            Increase(samples, counters => counters.FromGrid),
            Increase(samples, counters => counters.ToGrid),
            Increase(samples, counters => counters.Load),
            Increase(samples, counters => counters.Solar));

        return totals is { FromGrid: null, ToGrid: null, Load: null, Solar: null } ? null : totals;
    }

    // A counter that went down was reset, by the station or by another one put in its place, so the energy of
    // that step is not known and is left out rather than taken away.
    private static Energy? Increase(IReadOnlyList<StationSample> samples, Func<EnergyCounters, Energy?> select)
    {
        Energy? previous = null;
        Energy? total = null;

        foreach (var sample in samples)
        {
            if (select(sample.Counters) is not { } current)
                continue;

            if (previous is { } before)
                total = (total ?? default) + (current.WattHours >= before.WattHours ? current - before : default);

            previous = current;
        }

        return total;
    }
}
