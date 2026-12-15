using System.Windows;
using System.Windows.Media;

namespace MarstekOverlay.Desktop.Controls;

/// <summary>The chart of the panel, worded as the charts of the details window are: two bands that share the time
/// axis, the load above and the charge below, each with its title above it and its scale down its left side, and
/// the times along the bottom. Each band has a scale of its own, so the two lines never cross and neither can be
/// read against the other's scale. The charge band is too low for the whole scale to show anything, so it spans
/// only what the charge kept within over the period. Time on the battery is shaded in both.</summary>
public sealed class LoadChartView : ChartView
{
    private const double ScaleWidth = 26;
    private const double RightMargin = 6;
    private const double TitleHeight = 14;
    private const double BandGap = 6;
    private const double TimeAxisHeight = 14;
    private const double ChargeBandHeight = 20;
    private const double LowestLoadBandHeight = 16;
    private const double LineThickness = 1.5;

    private static readonly ChartLettering Letters = new(
        FontSize: 10,
        TitleHeight,
        TimeAxisHeight,
        LabelGap: 4,
        TimeMarkRoom: 45);

    // Anything lower leaves no room for the load band above the charge band, and the chart would draw nothing.
    public LoadChartView() => MinHeight = 2 * TitleHeight + LowestLoadBandHeight + BandGap + ChargeBandHeight + TimeAxisHeight;

    protected override ChartLettering Lettering => Letters;

    protected override double PlotWidth(Size size) => BandsAt(size) is { } bands ? bands.Load.Width : 0;

    protected override void OnRender(DrawingContext drawing)
    {
        PaintWholeArea(drawing);

        if (BandsAt(RenderSize) is not { } bands)
            return;

        var (load, charge) = bands;

        drawing.DrawRectangle(BandBrush, null, load);
        drawing.DrawRectangle(BandBrush, null, charge);
        DrawTitle(drawing, LoadTitle, load);
        DrawTitle(drawing, ChargeTitle, charge);

        if (DrawnChart is not { } chart)
            return;

        var (chargeFloor, chargeCeiling) = chart.ChargeScale;

        DrawTimeOnBattery(drawing, chart, load);
        DrawTimeOnBattery(drawing, chart, charge);
        DrawTimeAxis(drawing, chart, [load, charge]);
        DrawScaleEnds(drawing, load, ScaleFromZero, chart.LoadCeiling.Watts);
        DrawScaleEnds(drawing, charge, chargeFloor, chargeCeiling);

        DrawRuns(drawing, chart, Averages(chart.Load), load, ScaleFromZero, chart.LoadCeiling.Watts, LoadBrush, LoadFillBrush, LineThickness, load.Bottom);
        DrawRuns(drawing, chart, chart.Charge, charge, chargeFloor, chargeCeiling, ChargeBrush, ChargeFillBrush, LineThickness, charge.Bottom);
    }

    /// <returns>Nothing while the element is too small to hold the bands.</returns>
    private static (Rect Load, Rect Charge)? BandsAt(Size size)
    {
        var width = size.Width - ScaleWidth - RightMargin;
        var loadHeight = size.Height - 2 * TitleHeight - BandGap - ChargeBandHeight - TimeAxisHeight;

        if (width <= 0 || loadHeight < LowestLoadBandHeight)
            return null;

        var load = new Rect(ScaleWidth, TitleHeight, width, loadHeight);
        var charge = new Rect(ScaleWidth, load.Bottom + BandGap + TitleHeight, width, ChargeBandHeight);

        return (load, charge);
    }

    // The bands are too low for marks in between, and both ends of either scale are round values.
    private void DrawScaleEnds(DrawingContext drawing, Rect band, double floor, double ceiling)
    {
        DrawValueLabel(drawing, floor, band, PlaceInScale(floor, floor, ceiling, band, LineThickness));
        DrawValueLabel(drawing, ceiling, band, PlaceInScale(ceiling, floor, ceiling, band, LineThickness));
    }
}
