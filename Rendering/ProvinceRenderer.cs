using ProgressMap.Models;
using ProgressMap.Services;
using System.Windows;
using System.Windows.Media;

namespace ProgressMap.Rendering;

public static class ProvinceRenderer
{
    public static void Draw(
        DrawingContext drawingContext,
        IEnumerable<Province> provinces,
        double borderThickness)
    {
        var fill = Brushes.DarkSlateGray;
        var border = new Pen(Brushes.LightGray, borderThickness);

        foreach (var province in provinces)
        {
            StreamGeometry geometry = CreateGeometry(province);

            drawingContext.DrawGeometry(fill, border, geometry);
        }
    }

    private static StreamGeometry CreateGeometry(Province province)
    {
        var geometry = new StreamGeometry
        {
            FillRule = FillRule.EvenOdd
        };

        using (var context = geometry.Open())
        {
            foreach (var polygon in province.Polygons)
            {
                foreach (var ring in polygon.Rings)
                {
                    DrawRing(context, ring);
                }
            }
        }

        geometry.Freeze();

        return geometry;
    }

    private static void DrawRing(
        StreamGeometryContext context,
        List<GeoPoint> ring)
    {
        if (ring.Count < 3)
            return;

        Point start = MapProjection.Project(ring[0]);

        context.BeginFigure(start, true, true);

        var points = ring.Skip(1)
            .Select(MapProjection.Project)
            .ToList();

        context.PolyLineTo(points, true, false);
    }
}