using ProgressMap.Models;
using ProgressMap.Services;
using System.Windows;
using System.Windows.Media;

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

    public static Matrix CalculateTransform(
        Rect bounds,
        double scale,
        Vector offset)
    {
        Matrix matrix = Matrix.Identity;

        matrix.Translate(-bounds.X, -bounds.Y);
        matrix.Scale(scale, scale);
        matrix.Translate(offset.X, offset.Y);

        return matrix;
    }

    public static Vector CalculateZoomPanOffset(
        Rect bounds,
        Point mousePosition,
        double oldScale,
        double newScale,
        Vector panOffset,
        double viewportWidth,
        double viewportHeight)
    {
        Vector oldCenter = CalculateCenterOffset(
            bounds, oldScale, viewportWidth, viewportHeight);

        Vector newCenter = CalculateCenterOffset(
            bounds, newScale, viewportWidth, viewportHeight);

        Point mapPosition = new(
            (mousePosition.X - oldCenter.X - panOffset.X) / oldScale,
            (mousePosition.Y - oldCenter.Y - panOffset.Y) / oldScale
        );

        return new Vector(
            mousePosition.X - mapPosition.X * newScale - newCenter.X,
            mousePosition.Y - mapPosition.Y * newScale - newCenter.Y
        );
    }

    public static Vector ClampPanOffset(
        Rect bounds,
        double scale,
        double viewportWidth,
        double viewportHeight,
        double externalMargin,
        Vector panOffset)
    {
        double mapWidth = bounds.Width * scale;
        double mapHeight = bounds.Height * scale;

        Vector centerOffset = CalculateCenterOffset(
            bounds,
            scale,
            viewportWidth,
            viewportHeight
        );

        double minOffsetX;
        double maxOffsetX;
        double minOffsetY;
        double maxOffsetY;

        if (mapWidth <= viewportWidth - 2 * externalMargin)
        {
            minOffsetX = maxOffsetX = 0;
        }
        else
        {
            minOffsetX =
                viewportWidth - externalMargin - mapWidth - centerOffset.X;

            maxOffsetX =
                externalMargin - centerOffset.X;
        }

        if (mapHeight <= viewportHeight - 2 * externalMargin)
        {
            minOffsetY = maxOffsetY = 0;
        }
        else
        {
            minOffsetY =
                viewportHeight - externalMargin - mapHeight - centerOffset.Y;

            maxOffsetY =
                externalMargin - centerOffset.Y;
        }

        return new Vector(
            Math.Clamp(panOffset.X, minOffsetX, maxOffsetX),
            Math.Clamp(panOffset.Y, minOffsetY, maxOffsetY)
        );
    }
}