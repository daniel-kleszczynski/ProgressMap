using ProgressMap.Models;
using ProgressMap.Services;
using System.Windows;
using System.Windows.Media;

namespace ProgressMap.Rendering;

public static class CityRenderer
{
    public static void DrawCities(
        DrawingContext drawingContext,
        IReadOnlyList<City>? cities,
        City? selectedCity,
        City? hoveredCity,
        double scale,
        double cityMarkerRadius)
    {
        if (cities is null)
            return;

        var border = new Pen(
            Brushes.Black,
            1.0 / scale
        );

        double markerRadius = cityMarkerRadius / scale;

        foreach (var city in cities)
        {
            var location = new GeoPoint
            {
                Longitude = city.Longitude,
                Latitude = city.Latitude
            };

            Point position = MapProjection.Project(location);

            bool isSelected = city == selectedCity;
            bool isHovered = city == hoveredCity;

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
}