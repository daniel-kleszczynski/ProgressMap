using ProgressMap.Models;
using ProgressMap.Services;
using System.Windows;
using System.Windows.Media;

namespace ProgressMap.Interaction;

public static class CityHitTester
{
    public static City? FindCityAtPosition(
        Point mousePosition,
        IReadOnlyList<City>? cities,
        IReadOnlyDictionary<string, CityProgress>? cityProgress,
        Rect bounds,
        double scale,
        Vector offset,
        double pixelsPerDip,
        bool showCityProgress,
        double cityMarkerRadius,
        double cityMarkerHitRadius,
        double cityHitMargin,
        double progressBarWidth,
        double progressBarHeight,
        double progressBarSpacing)
    {
        if (cities is null)
            return null;

        City? closestMarkerCity = null;
        double closestMarkerDistance = double.MaxValue;

        City? closestLabelCity = null;
        double closestLabelDistance = double.MaxValue;

        foreach (var city in cities)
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

            if (markerDistance <= cityMarkerHitRadius &&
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

            double labelX = screenPosition.X + cityMarkerRadius + 4;
            double labelY = screenPosition.Y - nameText.Height / 2;

            double labelWidth = nameText.Width;
            double labelHeight = nameText.Height;

            if (showCityProgress &&
                cityProgress is not null &&
                cityProgress.TryGetValue(city.Id, out var progress))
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
                    Math.Max(progressText.Width, progressBarWidth)
                );

                labelHeight +=
                    2 +
                    progressText.Height +
                    progressBarSpacing +
                    progressBarHeight;
            }

            Rect labelBounds = new(
                labelX - cityHitMargin,
                labelY - cityHitMargin,
                labelWidth + 2 * cityHitMargin,
                labelHeight + 2 * cityHitMargin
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
}