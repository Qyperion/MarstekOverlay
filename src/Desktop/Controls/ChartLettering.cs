namespace MarstekOverlay.Desktop.Controls;

/// <summary>The size of the words a chart draws and the room it keeps for them: a title above every plot, the
/// marks of its scale left of it and the times below the lowest one.</summary>
/// <param name="FontSize">Of the titles and of every label.</param>
/// <param name="TitleHeight">The room above a plot for its title.</param>
/// <param name="TimeAxisHeight">The room below the lowest plot for the times.</param>
/// <param name="LabelGap">Between a mark of a scale and its plot, and between two times.</param>
/// <param name="TimeMarkRoom">How much of the time axis one mark needs for its time to stay clear of the next.</param>
public readonly record struct ChartLettering(
    double FontSize,
    double TitleHeight,
    double TimeAxisHeight,
    double LabelGap,
    double TimeMarkRoom);
