using FluentAssertions;

using MarstekOverlay.LocalApi.Models;
using MarstekOverlay.Monitoring;
using MarstekOverlay.Monitoring.History;
using MarstekOverlay.Monitoring.Outages;
using MarstekOverlay.Monitoring.Settings;
using MarstekOverlay.Monitoring.Supply;
using MarstekOverlay.TestSupport;

using Microsoft.Extensions.Options;

using Xunit;

namespace MarstekOverlay.UnitTests.MonitoringTests;

public class SampleHistoryTests
{
    // Standing still through an outage: a counter that moves tells of the mains.
    private const double GridCounter = 17121;

    private readonly PollClock _time = new();
    private readonly InMemorySampleStore _store = new();
    private readonly PowerSourceTracker _tracker = new();

    private SampleHistory _history;

    public SampleHistoryTests()
    {
        _history = CreateHistory();
    }

    private DateTimeOffset Now => _time.Now;

    [Fact]
    public void Record_NewAnswer_KeepsItsChargeFlowsAndSource()
    {
        // Act
        Record(StationReadings.Charging(Now, loadWatts: 250, soc: 80));

        // Assert
        var expected = new StationSample(Now, 80, new Power(2200), new Power(250), PowerSource.Mains, GridPower: new Power(-2450));
        _store.Samples.Should().Equal(expected);
        _history.Since(Now - PollClock.Interval).Should().Equal(expected);
    }

    [Fact]
    public void Record_FullBatteryOnMains_TakesTheLoadForTheGridsNotTheBatterys()
    {
        // Act
        Record(StationReadings.HoldingFull(Now, loadWatts: 300));

        // Assert
        _store.Samples.Should().Equal(new StationSample(Now, 100, Power.Zero, new Power(300), PowerSource.Mains, GridPower: Power.Zero));
    }

    [Fact]
    public void Record_NewAnswerAboutTheBattery_KeepsItsTemperatureInOneSample()
    {
        // Arrange
        var batteryReadAt = Now;
        Record(StationReadings.Charging(Now).WithBattery(batteryReadAt, temperatureCelsius: 24.5));

        // Act
        RecordAfterInterval(at => StationReadings.Charging(at).WithBattery(batteryReadAt, temperatureCelsius: 24.5));
        RecordAfterInterval(at => StationReadings.Charging(at).WithBattery(at, temperatureCelsius: 25));

        // Assert
        _store.Samples.Select(sample => sample.TemperatureCelsius).Should().Equal(24.5, null, 25);
        _history.Since(batteryReadAt).Should().Equal(_store.Samples);
    }

    [Fact]
    public void Record_AnswerAboutTheBatteryFromBeforeAGap_IsNotDatedToItsEnd()
    {
        // Arrange
        var batteryReadAt = Now;
        _time.Advance(TimeSpan.FromMinutes(10));

        // Act
        Record(StationReadings.Charging(Now).WithBattery(batteryReadAt, temperatureCelsius: 31));

        // Assert
        _store.Samples.Should().ContainSingle().Which.TemperatureCelsius.Should().BeNull();
    }

    [Fact]
    public void Record_SameAnswerAgain_AddsNothing()
    {
        // Arrange
        var failedPoll = StationReadings.HoldingFull(Now);
        Record(failedPoll);

        // Act
        _time.NextPoll();
        Record(failedPoll);

        // Assert
        _store.Samples.Should().ContainSingle();
    }

    [Fact]
    public void Record_OutageConfirmed_MarksTheSampleItBeganWith()
    {
        // Arrange
        Record(StationReadings.Charging(Now, soc: 90));
        _time.NextPoll();
        var startedAt = Now;

        // Act
        Record(StationReadings.OnBattery(Now, loadWatts: 200, soc: 90));
        var afterOneAnswer = _store.Samples[^1];
        RecordAfterInterval(at => StationReadings.OnBattery(at, loadWatts: 280, soc: 89));

        // Assert
        afterOneAnswer.Source.Should().Be(PowerSource.Mains);
        _store.Samples.Should().Equal(_history.Since(startedAt - PollClock.Interval));
        _store.Samples.Skip(1).Should().Equal(
            new StationSample(startedAt, 90, new Power(-200), new Power(200), PowerSource.Battery, GridPower: Power.Zero),
            new StationSample(Now, 89, new Power(-280), new Power(280), PowerSource.Battery, GridPower: Power.Zero));
    }

    [Fact]
    public void Record_OutageConfirmed_KeepsWhatElseTheSampleItMarksTold()
    {
        // Arrange
        Record(StationReadings.Answered(Now, soc: 90, ongridWatts: -2450, loadWatts: 250, GridCounter));
        _time.NextPoll();
        var startedAt = Now;
        var firstOnBattery = StationReadings.Answered(Now, soc: 90, ongridWatts: 0, loadWatts: 200, GridCounter)
            .WithBattery(Now, temperatureCelsius: 27);

        // Act
        Record(firstOnBattery, storedEnergy: new Energy(4640));
        RecordAfterInterval(at => StationReadings.Answered(at, soc: 89, ongridWatts: 0, loadWatts: 280, GridCounter));

        // Assert
        _store.Samples[1].Should().BeEquivalentTo(new StationSample(
            startedAt,
            90.625,
            new Power(-200),
            new Power(200),
            PowerSource.Battery,
            27,
            Power.Zero,
            new EnergyCounters(new Energy(GridCounter), ToGrid: null, Load: null, Solar: null)));
        _history.Since(startedAt).Should().Equal(_store.Samples.Skip(1));
    }

    [Fact]
    public void Record_StoredEnergyKnown_KeepsTheChargeFinerThanWholePercents()
    {
        // Act
        Record(StationReadings.OnBattery(Now, soc: 87), storedEnergy: new Energy(4480));
        RecordAfterInterval(at => StationReadings.OnBattery(at, soc: 87));

        // Assert
        _store.Samples.Select(sample => sample.SocPercent).Should().Equal(87.5, 87);
    }

    [Fact]
    public void Record_CountersOfTheAnswer_KeepsThoseThatHaveMoved()
    {
        // Arrange
        var status = new EnergySystemStatus
        {
            BatterySocPercent = 100,
            OngridPower = Power.Zero,
            OffgridPower = new Power(250),
            TotalGridInputEnergy = new Energy(17121),
            TotalGridOutputEnergy = new Energy(0),
            TotalPvEnergy = new Energy(0),
        };

        // Act
        Record(StationReadings.Answered(Now, status));

        // Assert
        _store.Samples.Should().ContainSingle().Which.Counters.Should().Be(new EnergyCounters(new Energy(17121), ToGrid: null, Load: null, Solar: null));
    }

    [Fact]
    public void Record_OutageOnAFullBatteryConfirmed_MarksEverySampleSinceTheChargeDropped()
    {
        // Arrange
        Record(StationReadings.HoldingFull(Now));
        _time.NextPoll();
        var droppedAt = Now;

        // Act
        Record(StationReadings.OnBattery(Now, soc: 99));
        for (var poll = 0; poll < 4; poll++)
            RecordAfterInterval(at => StationReadings.OnBattery(at, soc: 99));

        // Assert
        _store.Samples.Select(sample => sample.Source).Should().Equal(
            PowerSource.Mains, PowerSource.Battery, PowerSource.Battery, PowerSource.Battery, PowerSource.Battery, PowerSource.Battery);
        _store.Samples[1].At.Should().Be(droppedAt);
        _store.Samples[1].BatteryPower.Should().Be(new Power(-250));
        _history.Since(droppedAt).Should().Equal(_store.Samples.Skip(1));
    }

    [Fact]
    public void Restart_KeepsWhatWasRecordedBefore()
    {
        // Arrange
        var startedAt = Now;
        Record(StationReadings.HoldingFull(Now));
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        var recorded = _store.Samples;

        // Act
        _time.Advance(TimeSpan.FromMinutes(20));
        _history = CreateHistory();
        Record(StationReadings.HoldingFull(Now));

        // Assert
        _history.Since(startedAt).Should().Equal([.. recorded, _store.Samples[^1]]);
        _store.Samples.Should().HaveCount(3);
    }

    [Fact]
    public void Constructor_SamplesOlderThanRetention_DeletesThem()
    {
        // Arrange
        Record(StationReadings.HoldingFull(Now));
        _time.Advance(TimeSpan.FromDays(6));
        Record(StationReadings.HoldingFull(Now));
        var kept = _store.Samples[^1];

        // Act
        _time.Advance(TimeSpan.FromDays(2));
        _history = CreateHistory(retentionDays: 7);

        // Assert
        _store.Samples.Should().Equal(kept);
    }

    [Fact]
    public void Record_AsTimePasses_DeletesWhatOutlivedRetention()
    {
        // Arrange
        _history = CreateHistory(retentionDays: 1);
        var step = TimeSpan.FromMinutes(30);

        // Act
        for (var poll = 0; poll < 120; poll++)
        {
            Record(StationReadings.HoldingFull(Now));
            _time.Advance(step);
        }

        // Assert
        var oldest = _store.Samples[0].At;
        oldest.Should().BeOnOrAfter(Now - TimeSpan.FromDays(1) - TimeSpan.FromHours(1) - step);
        oldest.Should().BeBefore(Now - TimeSpan.FromHours(23));
    }

    [Fact]
    public void Since_WithinTheLatestDay_AnswersFromMemory()
    {
        // Arrange
        Record(StationReadings.HoldingFull(Now));
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        var latest = _store.Samples[^1];
        var readsBefore = _store.ReadCount;

        // Act
        var samples = _history.Since(Now);

        // Assert
        samples.Should().Equal(latest);
        _store.ReadCount.Should().Be(readsBefore);
    }

    [Fact]
    public void Since_FurtherBackThanIsKeptInMemory_ReadsTheStore()
    {
        // Arrange
        var startedAt = Now;
        Record(StationReadings.HoldingFull(Now));
        _time.Advance(TimeSpan.FromDays(2));
        Record(StationReadings.HoldingFull(Now));

        // Act
        var lately = _history.Since(Now - SampleHistory.KeptInMemory);
        var everything = _history.Since(startedAt);

        // Assert
        lately.Should().ContainSingle();
        everything.Should().Equal(_store.Samples).And.HaveCount(2);
    }

    [Fact]
    public void Between_WithinTheLatestDay_AnswersFromMemoryWithBothEndsIncluded()
    {
        // Arrange
        Record(StationReadings.HoldingFull(Now));
        var from = Now;
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        var to = Now;
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        var readsBefore = _store.ReadCount;

        // Act
        var samples = _history.Between(from, to);

        // Assert
        samples.Select(sample => sample.At).Should().Equal(from, from + PollClock.Interval, to);
        _store.ReadCount.Should().Be(readsBefore);
    }

    [Fact]
    public void Between_FurtherBackThanIsKeptInMemory_ReadsOnlyThatStretchFromTheStore()
    {
        // Arrange
        var startedAt = Now;
        Record(StationReadings.HoldingFull(Now));
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        _time.Advance(TimeSpan.FromDays(2));
        Record(StationReadings.HoldingFull(Now));

        // Act
        var samples = _history.Between(startedAt, startedAt + PollClock.Interval);

        // Assert
        samples.Should().Equal(_store.Samples.Take(2));
    }

    [Fact]
    public void LoadAcross_NoOutageCrossesABound_ReadsNothing()
    {
        // Arrange
        var bound = Now;
        var readsBefore = _store.ReadCount;
        Outage[] outages = [OutageRecords.Finished(bound - TimeSpan.FromHours(2), TimeSpan.FromHours(1))];

        // Act
        var load = _history.LoadAcross(outages, [bound]);

        // Assert
        load.Should().BeSameAs(RecordedLoad.None);
        _store.ReadCount.Should().Be(readsBefore);
    }

    [Fact]
    public void LoadAcross_OutageAcrossABound_SharesItsEnergyByTheLoadRecordedThroughIt()
    {
        // Arrange
        var startedAt = Now;
        Record(StationReadings.OnBattery(Now, loadWatts: 100));
        RecordAfterInterval(at => StationReadings.OnBattery(at, loadWatts: 100));
        var bound = Now;
        RecordAfterInterval(at => StationReadings.OnBattery(at, loadWatts: 300));
        RecordAfterInterval(at => StationReadings.OnBattery(at, loadWatts: 300));
        var outage = OutageRecords.Finished(startedAt, Now - startedAt, wattHours: 10);

        // Act
        var load = _history.LoadAcross([outage], [bound]);

        // Assert
        load.ShareOf(outage, bound, Now).Should().BeApproximately(500.0 / 600, 0.000_1);
    }

    [Fact]
    public void DeleteBefore_RemovesTheEarlierSamplesFromTheStoreAndFromMemory()
    {
        // Arrange
        var startedAt = Now;
        Record(StationReadings.HoldingFull(Now));
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        RecordAfterInterval(at => StationReadings.HoldingFull(at));
        var kept = _store.Samples[^1];

        // Act
        var deleted = _history.DeleteBefore(Now);

        // Assert
        deleted.Should().Be(2);
        _store.Samples.Should().Equal(kept);
        _history.Since(startedAt).Should().Equal(kept);
    }

    [Fact]
    public void Record_AnswerWhoseSampleWasDeleted_IsNotTakenForANewOne()
    {
        // Arrange
        var answer = StationReadings.HoldingFull(Now);
        Record(answer);
        _history.DeleteBefore(DateTimeOffset.MaxValue);

        // Act
        Record(answer);
        var afterTheSameAnswer = _store.Samples;
        RecordAfterInterval(at => StationReadings.HoldingFull(at));

        // Assert
        afterTheSameAnswer.Should().BeEmpty();
        _store.Samples.Should().ContainSingle().Which.At.Should().Be(Now);
    }

    [Fact]
    public void Record_OutageConfirmedAfterItsFirstSampleWasDeleted_DoesNotBringThatSampleBack()
    {
        // Arrange
        Record(StationReadings.Charging(Now, soc: 90));
        RecordAfterInterval(at => StationReadings.OnBattery(at, soc: 90));
        _history.DeleteBefore(DateTimeOffset.MaxValue);

        // Act
        RecordAfterInterval(at => StationReadings.OnBattery(at, soc: 89));

        // Assert
        _store.Samples.Should().ContainSingle().Which.At.Should().Be(Now);
        _history.Since(Now - SampleHistory.KeptInMemory).Should().Equal(_store.Samples);
    }

    [Fact]
    public void LongestBridgedGap_FollowsThePollInterval()
    {
        // Act
        var history = CreateHistory(pollIntervalSeconds: 60);

        // Assert
        _history.LongestBridgedGap.Should().Be(TimeSpan.FromSeconds(4 * (30 + 4)));
        history.LongestBridgedGap.Should().Be(TimeSpan.FromSeconds(4 * (60 + 4)));
    }

    [Fact]
    public void LongestTemperatureGap_FollowsTheSlowPoll()
    {
        // Act
        var history = CreateHistory(slowPollIntervalSeconds: 600);

        // Assert
        _history.LongestTemperatureGap.Should().Be(TimeSpan.FromSeconds(3 * (300 + 30 + 4)));
        history.LongestTemperatureGap.Should().Be(TimeSpan.FromSeconds(3 * (600 + 30 + 4)));
    }

    private SampleHistory CreateHistory(int retentionDays = 7, int pollIntervalSeconds = 30, int slowPollIntervalSeconds = 300) => new(
        _store,
        Options.Create(new HistorySettings { RetentionDays = retentionDays }),
        Options.Create(new PollingSettings { IntervalSeconds = pollIntervalSeconds, SlowIntervalSeconds = slowPollIntervalSeconds }),
        _time);

    private void Record(StationSnapshot snapshot, Energy? storedEnergy = null) => _history.Record(_tracker.Update(snapshot), snapshot, storedEnergy);

    private void RecordAfterInterval(Func<DateTimeOffset, StationSnapshot> read)
    {
        Record(read(_time.NextPoll()));
    }
}
