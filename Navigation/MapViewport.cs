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

    public static Vector CalculateCenterOffset(
        Rect bounds,
        double scale,
        double viewportWidth,
        double viewportHeight)
    {
        double offsetX = (viewportWidth - bounds.Width * scale) / 2;
        double offsetY = (viewportHeight - bounds.Height * scale) / 2;

        return new Vector(offsetX, offsetY);
    }
}