using FluentAssertions;

using MarstekOverlay.LocalApi.Models;
using MarstekOverlay.Monitoring.History;
using MarstekOverlay.Monitoring.Supply;

using Xunit;

namespace MarstekOverlay.UnitTests.MonitoringTests;

public class EnergyTotalsTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 12, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Over_CountersThatMoved_AddUpWhatEachWentUpBy()
    {
        // Arrange
        StationSample[] samples =
        [
            Sample(minutes: 0, fromGrid: 17000, solar: 500),
            Sample(minutes: 1, fromGrid: 17040, solar: 500),
            Sample(minutes: 2, fromGrid: 17100, solar: 520),
        ];

        // Act
        var totals = EnergyTotals.Over(samples);

        // Assert
        totals.Should().Be(new EnergyTotals(new Energy(100), ToGrid: null, Load: null, Solar: new Energy(20)));
    }

    [Fact]
    public void Over_TimeTheAppDidNotWatch_CountsWhatTheStationCountedMeanwhile()
    {
        // Arrange
        StationSample[] samples = [Sample(minutes: 0, fromGrid: 17000), Sample(minutes: 3 * 24 * 60, fromGrid: 24000)];

        // Act
        var totals = EnergyTotals.Over(samples);

        // Assert
        totals.Should().BeEquivalentTo(new { FromGrid = new Energy(7000) });
    }

    [Fact]
    public void Over_CounterThatWentDown_LeavesThatStepOut()
    {
        // Arrange
        StationSample[] samples =
        [
            Sample(minutes: 0, fromGrid: 17000),
            Sample(minutes: 1, fromGrid: 17040),
            Sample(minutes: 2, fromGrid: 10),
            Sample(minutes: 3, fromGrid: 30),
        ];

        // Act
        var totals = EnergyTotals.Over(samples);

        // Assert
        totals.Should().BeEquivalentTo(new { FromGrid = new Energy(60) });
    }

    [Fact]
    public void Over_CounterThatStoodStill_IsKnownToHaveCountedNothing()
    {
        // Act
        var totals = EnergyTotals.Over([Sample(minutes: 0, fromGrid: 17000), Sample(minutes: 1), Sample(minutes: 2, fromGrid: 17000)]);

        // Assert
        totals.Should().Be(new EnergyTotals(new Energy(0), ToGrid: null, Load: null, Solar: null));
    }

    [Fact]
    public void Over_NoCounterReadTwice_IsNothing()
    {
        // Act
        var totals = EnergyTotals.Over([Sample(minutes: 0, fromGrid: 17000), Sample(minutes: 1, solar: 500)]);

        // Assert
        totals.Should().BeNull();
    }

    private static StationSample Sample(double minutes, double? fromGrid = null, double? solar = null) => new(
        Start + TimeSpan.FromMinutes(minutes),
        100,
        Power.Zero,
        new Power(250),
        PowerSource.Mains,
        Counters: new EnergyCounters(
            fromGrid is { } grid ? new Energy(grid) : null,
            ToGrid: null,
            Load: null,
            solar is { } pv ? new Energy(pv) : null));
}
