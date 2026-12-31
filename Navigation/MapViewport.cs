using System.Windows;

namespace ProgressMap.Navigation;

public static class MapViewport
{
    public static double CalculateScale(
        Rect bounds,
        double viewportWidth,
        double viewportHeight,
        double margin)
    {
        double availableWidth = viewportWidth - 2 * margin;
        double availableHeight = viewportHeight - 2 * margin;

        return Math.Min(
            availableWidth / bounds.Width,
            availableHeight / bounds.Height
        );
    }
}