using ProgressMap.Models;
using ProgressMap.Services;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ProgressMap.Controls;

public class ProvinceMapControl : FrameworkElement
{
    private const double MinZoom = 0.5;
    private const double MaxZoom = 5.0;
    private const double ZoomFactor = 1.15;
    private const double MapMargin = 30;
    private const double BorderThickness = 0.02;

    private double _zoom = 1.0;
    

    public static readonly DependencyProperty ProvincesProperty =
        DependencyProperty.Register(
            nameof(Provinces),
            typeof(IReadOnlyList<Province>),
            typeof(ProvinceMapControl),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender
            )
        );

    public IReadOnlyList<Province>? Provinces
    {
        get => (IReadOnlyList<Province>?)GetValue(ProvincesProperty);
        set => SetValue(ProvincesProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        drawingContext.DrawRectangle(
            Brushes.Transparent,
            null,
            new Rect(0, 0, ActualWidth, ActualHeight)
        );

        Rect mapBounds = CalculateBounds();

        if (!CanRender(mapBounds))
            return;

        double scale = CalculateScale(mapBounds) * _zoom;
        Vector offset = CalculateCenterOffset(mapBounds, scale);

        ApplyMapTransform(drawingContext, mapBounds, scale, offset);

        try
        {
            DrawProvinces(drawingContext);
        }
        finally
        {
            RestoreDrawingContext(drawingContext);
        }
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);

        double factor = e.Delta > 0 ? ZoomFactor : 1.0 / ZoomFactor;

        _zoom = Math.Clamp(
            _zoom * factor,
            MinZoom,
            MaxZoom
        );

        InvalidateVisual();

        e.Handled = true;
    }
    private bool CanRender(Rect bounds)
    {
        return !bounds.IsEmpty
            && bounds.Width > 0
            && bounds.Height > 0
            && ActualWidth > 2 * MapMargin
            && ActualHeight > 2 * MapMargin;
    }

    private double CalculateScale(Rect bounds)
    {
        double availableWidth = ActualWidth - 2 * MapMargin;
        double availableHeight = ActualHeight - 2 * MapMargin;

        return Math.Min(
            availableWidth / bounds.Width,
            availableHeight / bounds.Height
        );
    }

    private Vector CalculateCenterOffset(Rect bounds, double scale)
    {
        double offsetX = (ActualWidth - bounds.Width * scale) / 2;
        double offsetY = (ActualHeight - bounds.Height * scale) / 2;

        return new Vector(offsetX, offsetY);
    }

    private static void ApplyMapTransform(
        DrawingContext drawingContext,
        Rect bounds,
        double scale,
        Vector offset)
    {
        drawingContext.PushTransform(
            new TranslateTransform(offset.X, offset.Y)
        );

        drawingContext.PushTransform(
            new ScaleTransform(scale, scale)
        );

        drawingContext.PushTransform(
            new TranslateTransform(-bounds.X, -bounds.Y)
        );
    }

    private void DrawProvinces(DrawingContext drawingContext)
    {
        var fill = Brushes.DarkSlateGray;
        var border = new Pen(Brushes.LightGray, BorderThickness);

        foreach (var province in Provinces ?? Array.Empty<Province>())
        {
            StreamGeometry geometry = CreateProvinceGeometry(province);

            drawingContext.DrawGeometry(fill, border, geometry);
        }
    }

    private static StreamGeometry CreateProvinceGeometry(Province province)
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

    private static void RestoreDrawingContext(DrawingContext drawingContext)
    {
        drawingContext.Pop();
        drawingContext.Pop();
        drawingContext.Pop();
    }

    private Rect CalculateBounds()
    {
        var points = (Provinces ?? Array.Empty<Province>())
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
}