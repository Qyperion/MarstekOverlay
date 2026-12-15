using FluentAssertions;

using MarstekOverlay.Monitoring.History;

using Xunit;

namespace MarstekOverlay.UnitTests.MonitoringTests;

public class TemperatureScaleTests
{
    [Fact]
    public void Around_NoReadings_IsWhatABatteryIndoorsKeepsTo()
    {
        TemperatureScale.Around([]).Should().Be(TemperatureScale.Indoors).And.Be(new TemperatureScale(20, 30));
    }

    [Theory]
    [InlineData(18.5, 31, 15, 35)]
    [InlineData(20, 29, 15, 30)]
    [InlineData(-3, 7, -5, 10)]
    public void Around_TemperatureThatMoved_SpansWhatItPassedThrough(double lowest, double highest, double floor, double ceiling)
    {
        TemperatureScale.Around([highest, lowest, (lowest + highest) / 2]).Should().Be(new TemperatureScale(floor, ceiling));
    }

    [Theory]
    // The scale grows on the side the readings are nearer to, so that they stay off its ends.
    [InlineData(24, 24, 20, 30)]
    [InlineData(26, 26, 20, 30)]
    [InlineData(21, 21.5, 15, 25)]
    [InlineData(-1, 0, -5, 5)]
    public void Around_SteadyTemperature_KeepsTheNarrowestSpan(double lowest, double highest, double floor, double ceiling)
    {
        // Act
        var scale = TemperatureScale.Around([lowest, highest]);

        // Assert
        scale.Should().Be(new TemperatureScale(floor, ceiling));
        (scale.CeilingCelsius - scale.FloorCelsius).Should().Be(TemperatureScale.NarrowestSpanCelsius);
    }
}
