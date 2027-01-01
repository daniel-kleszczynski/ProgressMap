using ProgressMap.Models;
using ProgressMap.Services;
using System.Windows;

namespace ProgressMap.Navigation;

public static class MapViewport
{
    public static Rect CalculateBounds(
    IReadOnlyList<Province>? provinces)
    {
        var points = (provinces ?? Array.Empty<Province>())
            .SelectMany(p => p.Polygons)
            .SelectMany(p => p.Rings)
            .SelectMany(r => r)
            .Select(MapProjection.Project)
            .ToList();

        if (points.Count == 0)
            return Rect.Empty;

        double minX = points.Min(p => p.X);
        double maxX = points.Max(p => p.X);
        double minY = points.Min(p => p.Y);
        double maxY = points.Max(p => p.Y);

        return new Rect(
            minX,
            minY,
            maxX - minX,
            maxY - minY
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

    public static bool CanRender(
        Rect bounds,
        double viewportWidth,
        double viewportHeight,
        double margin)
    {
        return !bounds.IsEmpty
            && bounds.Width > 0
            && bounds.Height > 0
            && viewportWidth > 2 * margin
            && viewportHeight > 2 * margin;
    }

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