using System.Windows;
using ProgressMap.Models;

namespace ProgressMap.Services;

public static class MapProjection
{
    public static Point Project(GeoPoint point)
    {
        return new Point(
            point.Longitude,
            -point.Latitude
        );
    }
}