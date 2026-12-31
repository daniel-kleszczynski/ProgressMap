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
    private const double ExternalMapMargin = 100;
    private const double BorderThickness = 0.01;
    private const double CityMarkerRadius = 5;

    private const double ProgressBarWidth = 100;
    private const double ProgressBarHeight = 6;
    private const double ProgressBarSpacing = 5;
    private const double CityHitMargin = 6;
    private const double CityMarkerHitRadius = 10;

    private double _zoom = 1.0;
    private Vector _panOffset = new(0, 0);

    private const double EdgeScrollZone = 30;
    private const double EdgeScrollSpeed = 1500;
    private const double ProgressVisibilityZoom = 1.5;
    private const double DragSpeedMultiplier = 2.0;
    private bool ShowCityProgress => _zoom >= ProgressVisibilityZoom;

    private readonly System.Windows.Threading.DispatcherTimer _scrollTimer;
    private Point _mousePosition;
    private City? _hoveredCity;

    private static readonly TimeSpan DragHoldDuration =
    TimeSpan.FromSeconds(0.05);

    private readonly System.Windows.Threading.DispatcherTimer _dragTimer;

    private bool _isDragPending;
    private bool _isDragging;

    private Point _lastDragPosition;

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

    public static readonly DependencyProperty CitiesProperty =
    DependencyProperty.Register(
        nameof(Cities),
        typeof(IReadOnlyList<City>),
        typeof(ProvinceMapControl),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.AffectsRender
        )
    );

    public IReadOnlyList<City>? Cities
    {
        get => (IReadOnlyList<City>?)GetValue(CitiesProperty);
        set => SetValue(CitiesProperty, value);
    }

    public static readonly DependencyProperty CityProgressProperty =
    DependencyProperty.Register(
        nameof(CityProgress),
        typeof(IReadOnlyDictionary<string, CityProgress>),
        typeof(ProvinceMapControl),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.AffectsRender
        )
    );

    public IReadOnlyDictionary<string, CityProgress>? CityProgress
    {
        get => (IReadOnlyDictionary<string, CityProgress>?)
            GetValue(CityProgressProperty);

        set => SetValue(CityProgressProperty, value);
    }

    public static readonly DependencyProperty SelectedCityProperty =
    DependencyProperty.Register(
        nameof(SelectedCity),
        typeof(City),
        typeof(ProvinceMapControl),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.AffectsRender |
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault
        )
    );

    public City? SelectedCity
    {
        get => (City?)GetValue(SelectedCityProperty);
        set => SetValue(SelectedCityProperty, value);
    }

    public ProvinceMapControl()
    {
        _scrollTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };

        _scrollTimer.Tick += OnScrollTimerTick;

        _dragTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = DragHoldDuration
        };

        _dragTimer.Tick += OnDragTimerTick;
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
        Vector offset = CalculateCenterOffset(mapBounds, scale) + _panOffset;

        ApplyMapTransform(drawingContext, mapBounds, scale, offset);

        try
        {
            DrawProvinces(drawingContext);
            DrawCities(drawingContext, scale);
            DrawCityLabels(drawingContext, scale);
        }
        finally
        {
            RestoreDrawingContext(drawingContext);
        }
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);

        double factor = e.Delta > 0
            ? ZoomFactor
            : 1.0 / ZoomFactor;

        double newZoom = Math.Clamp(
            _zoom * factor,
            MinZoom,
            MaxZoom
        );

        ZoomAtPosition(e.GetPosition(this), newZoom);

        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        _mousePosition = e.GetPosition(this);

        if (_isDragging)
        {
            Vector movement = _mousePosition - _lastDragPosition;

            _panOffset -= movement * DragSpeedMultiplier;
            _lastDragPosition = _mousePosition;

            ClampPanOffset();
            InvalidateVisual();

            e.Handled = true;
            return;
        }

        City? hoveredCity = FindCityAtPosition(_mousePosition);

        if (_hoveredCity != hoveredCity)
        {
            _hoveredCity = hoveredCity;
            InvalidateVisual();
        }
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);

        _mousePosition = e.GetPosition(this);
        _scrollTimer.Start();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        _scrollTimer.Stop();

        _hoveredCity = null;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        Point mousePosition = e.GetPosition(this);

        City? city = FindCityAtPosition(mousePosition);

        if (city is not null)
        {
            SetCurrentValue(SelectedCityProperty, city);
            e.Handled = true;
            return;
        }

        // Empty map: clear selection and prepare dragging.
        SetCurrentValue(SelectedCityProperty, null);

        _isDragPending = true;
        _isDragging = false;

        _lastDragPosition = mousePosition;

        CaptureMouse();
        _dragTimer.Start();

        e.Handled = true;
    }      

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        StopDragging();

        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        StopDragging();
    }

    private void StopDragging()
    {
        _dragTimer.Stop();

        _isDragPending = false;
        _isDragging = false;

        if (IsMouseCaptured)
            ReleaseMouseCapture();
    }

    private void OnScrollTimerTick(object? sender, EventArgs e)
    {
        if (_isDragPending || _isDragging)
            return;

        Vector direction = CalculateScrollDirection();

        if (direction.LengthSquared == 0)
            return;

        double seconds = _scrollTimer.Interval.TotalSeconds;

        _panOffset += direction * EdgeScrollSpeed * seconds;

        ClampPanOffset();

        InvalidateVisual();
    }

    private Vector CalculateScrollDirection()
    {
        double x = 0;
        double y = 0;

        if (_mousePosition.X < EdgeScrollZone)
            x = 1;
        else if (_mousePosition.X > ActualWidth - EdgeScrollZone)
            x = -1;

        if (_mousePosition.Y < EdgeScrollZone)
            y = 1;
        else if (_mousePosition.Y > ActualHeight - EdgeScrollZone)
            y = -1;

        return new Vector(x, y);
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
    private void ClampPanOffset()
    {
        Rect bounds = CalculateBounds();

        if (!CanRender(bounds))
            return;

        double scale = CalculateScale(bounds) * _zoom;

        double mapWidth = bounds.Width * scale;
        double mapHeight = bounds.Height * scale;

        Vector centerOffset = CalculateCenterOffset(bounds, scale);

        double minOffsetX;
        double maxOffsetX;

        double minOffsetY;
        double maxOffsetY;

        if (mapWidth <= ActualWidth - 2 * ExternalMapMargin)
        {
            // Small map: keep it centered.
            minOffsetX = maxOffsetX = 0;
        }
        else
        {
            minOffsetX =
                ActualWidth - ExternalMapMargin - mapWidth - centerOffset.X;

            maxOffsetX =
                ExternalMapMargin - centerOffset.X;
        }

        if (mapHeight <= ActualHeight - 2 * ExternalMapMargin)
        {
            minOffsetY = maxOffsetY = 0;
        }
        else
        {
            minOffsetY =
                ActualHeight - ExternalMapMargin - mapHeight - centerOffset.Y;

            maxOffsetY =
                ExternalMapMargin - centerOffset.Y;
        }

        _panOffset.X = Math.Clamp(
            _panOffset.X,
            minOffsetX,
            maxOffsetX
        );

        _panOffset.Y = Math.Clamp(
            _panOffset.Y,
            minOffsetY,
            maxOffsetY
        );
    }

    private void ZoomAtPosition(Point mousePosition, double newZoom)
    {
        Rect bounds = CalculateBounds();

        if (!CanRender(bounds))
            return;

        double oldScale = CalculateScale(bounds) * _zoom;
        double newScale = CalculateScale(bounds) * newZoom;

        Vector oldCenter = CalculateCenterOffset(bounds, oldScale);
        Vector newCenter = CalculateCenterOffset(bounds, newScale);

        // Find the map coordinate currently under the cursor.
        Point mapPosition = new Point(
            (mousePosition.X - oldCenter.X - _panOffset.X) / oldScale,
            (mousePosition.Y - oldCenter.Y - _panOffset.Y) / oldScale
        );

        // Adjust panning so that the same map coordinate
        // remains under the cursor after zooming.
        _panOffset = new Vector(
            mousePosition.X - mapPosition.X * newScale - newCenter.X,
            mousePosition.Y - mapPosition.Y * newScale - newCenter.Y
        );

        _zoom = newZoom;

        ClampPanOffset();
        InvalidateVisual();
    }

    private void DrawCities(DrawingContext drawingContext, double scale)
    {
        if (Cities is null)
            return;

        var fill = Brushes.Gold;
        var border = new Pen(Brushes.Black, 1.0 / scale);

        double markerRadius = CityMarkerRadius / scale;

        foreach (var city in Cities)
        {
            var location = new GeoPoint
            {
                Longitude = city.Longitude,
                Latitude = city.Latitude
            };

            Point position = MapProjection.Project(location);

            bool isSelected = city == SelectedCity;
            bool isHovered = city == _hoveredCity;

            var markerFill = isSelected
                ? Brushes.LimeGreen
                : isHovered
                    ? Brushes.White
                    : Brushes.Gold;

            double radius = isSelected
                ? markerRadius * 1.8
                : isHovered
                    ? markerRadius * 1.5
                    : markerRadius;

            drawingContext.DrawEllipse(
                markerFill,
                border,
                position,
                radius,
                radius
            );
        }
    }
    private void DrawCityLabels(DrawingContext drawingContext, double scale)
    {
        if (Cities is null)
            return;

        Rect bounds = CalculateBounds();

        if (!CanRender(bounds))
            return;

        Vector offset = CalculateCenterOffset(bounds, scale) + _panOffset;

        var occupiedAreas = new List<Rect>();

        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        foreach (var city in Cities.OrderByDescending(c => c == SelectedCity))
        {
            var location = new GeoPoint
            {
                Longitude = city.Longitude,
                Latitude = city.Latitude
            };

            Point position = MapProjection.Project(location);

            var nameText = new FormattedText(
                city.Name,
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                12,
                Brushes.White,
                pixelsPerDip
            );

            Point screenPosition = new(
    (position.X - bounds.X) * scale + offset.X,
    (position.Y - bounds.Y) * scale + offset.Y
);

            double labelX = screenPosition.X + CityMarkerRadius + 4;
            double labelY = screenPosition.Y - nameText.Height / 2;

            double labelWidth = nameText.Width;
            double labelHeight = nameText.Height;

            CityProgress? progress = null;

            if (CityProgress is not null)
            {
                CityProgress.TryGetValue(city.Id, out progress);
            }

            bool showProgress = (ShowCityProgress || city == SelectedCity) && progress is not null;

            if (showProgress)
            {
                string progressLabel =
                    $"{progress!.CurrentPoints} / {progress.RequiredPoints} PP " +
                    $"({progress.Percentage:F1}%)";

                var progressText = new FormattedText(
                    progressLabel,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    10,
                    Brushes.LightGray,
                    pixelsPerDip
                );

                labelWidth = Math.Max(
                    labelWidth,
                    Math.Max(progressText.Width, ProgressBarWidth)
                );

                labelHeight +=
                    2 +
                    progressText.Height +
                    ProgressBarSpacing +
                    ProgressBarHeight;
            }

            Rect labelBounds = new(
                labelX,
                labelY,
                labelWidth,
                labelHeight
            );

            labelBounds.Inflate(4, 4);

            if (occupiedAreas.Any(area => area.IntersectsWith(labelBounds)))
                continue;

            occupiedAreas.Add(labelBounds);
            
            drawingContext.PushTransform(
                new TranslateTransform(position.X, position.Y)
            );

            drawingContext.PushTransform(
                new ScaleTransform(1.0 / scale, 1.0 / scale)
            );

            try
            {
                double x = CityMarkerRadius + 4;
                double y = -nameText.Height / 2;

                drawingContext.DrawText(
                    nameText,
                    new Point(x, y)
                );

                if (ShowCityProgress && progress is not null)
                {
                    string progressLabel =
                        $"{progress.CurrentPoints} / {progress.RequiredPoints} PP " +
                        $"({progress.Percentage:F1}%)";

                    var progressText = new FormattedText(
                        progressLabel,
                        System.Globalization.CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        new Typeface("Segoe UI"),
                        10,
                        Brushes.LightGray,
                        pixelsPerDip
                    );

                    double progressTextY = y + nameText.Height + 2;

                    drawingContext.DrawText(
                        progressText,
                        new Point(x, progressTextY)
                    );

                    double barY =
                        progressTextY +
                        progressText.Height +
                        ProgressBarSpacing;

                    DrawProgressBar(
                        drawingContext,
                        progress,
                        x,
                        barY
                    );
                }
            }
            finally
            {
                drawingContext.Pop();
                drawingContext.Pop();
            }
        }
    }

    private static void DrawProgressBar(
    DrawingContext drawingContext,
    CityProgress progress,
    double x,
    double y)
    {
        double percentage = progress.Percentage / 100.0;

        var background = new Rect(
            x,
            y,
            ProgressBarWidth,
            ProgressBarHeight
        );

        var foreground = new Rect(
            x,
            y,
            ProgressBarWidth * percentage,
            ProgressBarHeight
        );

        drawingContext.DrawRoundedRectangle(
            Brushes.DimGray,
            null,
            background,
            3,
            3
        );

        drawingContext.DrawRoundedRectangle(
            percentage >= 1.0 ? Brushes.ForestGreen : Brushes.Goldenrod,
            null,
            foreground,
            3,
            3
        );
    }

    private City? FindCityAtPosition(Point mousePosition)
    {
        if (Cities is null)
            return null;

        Rect bounds = CalculateBounds();

        if (!CanRender(bounds))
            return null;

        double scale = CalculateScale(bounds) * _zoom;
        Vector offset = CalculateCenterOffset(bounds, scale) + _panOffset;

        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        City? closestMarkerCity = null;
        double closestMarkerDistance = double.MaxValue;

        City? closestLabelCity = null;
        double closestLabelDistance = double.MaxValue;

        foreach (var city in Cities)
        {
            Point mapPosition = MapProjection.Project(new GeoPoint
            {
                Longitude = city.Longitude,
                Latitude = city.Latitude
            });

            Point screenPosition = new(
                (mapPosition.X - bounds.X) * scale + offset.X,
                (mapPosition.Y - bounds.Y) * scale + offset.Y
            );

            // Check marker distance.
            double markerDistance =
                (screenPosition - mousePosition).Length;

            if (markerDistance <= CityMarkerHitRadius &&
                markerDistance < closestMarkerDistance)
            {
                closestMarkerCity = city;
                closestMarkerDistance = markerDistance;
            }

            // Calculate label dimensions.
            var nameText = new FormattedText(
                city.Name,
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                12,
                Brushes.White,
                pixelsPerDip
            );

            double labelX = screenPosition.X + CityMarkerRadius + 4;
            double labelY = screenPosition.Y - nameText.Height / 2;

            double labelWidth = nameText.Width;
            double labelHeight = nameText.Height;

            if (ShowCityProgress &&
                CityProgress is not null &&
                CityProgress.TryGetValue(city.Id, out var progress))
            {
                string progressLabel =
                    $"{progress.CurrentPoints} / {progress.RequiredPoints} PP " +
                    $"({progress.Percentage:F1}%)";

                var progressText = new FormattedText(
                    progressLabel,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    10,
                    Brushes.LightGray,
                    pixelsPerDip
                );

                labelWidth = Math.Max(
                    labelWidth,
                    Math.Max(progressText.Width, ProgressBarWidth)
                );

                labelHeight +=
                    2 +
                    progressText.Height +
                    ProgressBarSpacing +
                    ProgressBarHeight;
            }

            Rect labelBounds = new(
                labelX - CityHitMargin,
                labelY - CityHitMargin,
                labelWidth + 2 * CityHitMargin,
                labelHeight + 2 * CityHitMargin
            );

            if (labelBounds.Contains(mousePosition))
            {
                // Distance to the label's center.
                Point labelCenter = new(
                    labelBounds.X + labelBounds.Width / 2,
                    labelBounds.Y + labelBounds.Height / 2
                );

                double labelDistance =
                    (labelCenter - mousePosition).Length;

                if (labelDistance < closestLabelDistance)
                {
                    closestLabelCity = city;
                    closestLabelDistance = labelDistance;
                }
            }
        }

        // Marker selection always takes priority.
        return closestMarkerCity ?? closestLabelCity;
    }

    private void OnDragTimerTick(object? sender, EventArgs e)
    {
        _dragTimer.Stop();

        if (!_isDragPending || Mouse.LeftButton != MouseButtonState.Pressed)
            return;

        _isDragPending = false;
        _isDragging = true;

        _lastDragPosition = Mouse.GetPosition(this);
    }
}