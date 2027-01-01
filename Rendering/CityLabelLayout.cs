using System.Windows;

namespace ProgressMap.Rendering;

public static class CityLabelLayout
{
    public static Rect CalculateLabelBounds(
        Point screenPosition,
        double markerRadius,
        double textWidth,
        double textHeight,
        double padding = 4)
    {
        double labelX = screenPosition.X + markerRadius + 4;
        double labelY = screenPosition.Y - textHeight / 2;

        Rect bounds = new(
            labelX,
            labelY,
            textWidth,
            textHeight
        );

        bounds.Inflate(padding, padding);

        return bounds;
    }

    public static bool TryReserveLabel(
        Rect labelBounds,
        List<Rect> occupiedAreas)
    {
        if (occupiedAreas.Any(
            area => area.IntersectsWith(labelBounds)))
        {
            return false;
        }

        occupiedAreas.Add(labelBounds);

        return true;
    }
}