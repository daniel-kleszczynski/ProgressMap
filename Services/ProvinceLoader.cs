using System.IO;
using System.Text.Json;
using ProgressMap.Models;

namespace ProgressMap.Services;

public static class ProvinceLoader
{
    public static List<Province> Load(string filePath)
    {
        string json = File.ReadAllText(filePath);

        using JsonDocument document = JsonDocument.Parse(json);

        var provinces = new List<Province>();

        foreach (var feature in document.RootElement
                     .GetProperty("features").EnumerateArray())
        {
            var properties = feature.GetProperty("properties");
            var geometry = feature.GetProperty("geometry");

            string type = geometry.GetProperty("type").GetString() ?? "";

            var province = new Province
            {
                Id = properties.GetProperty("shapeISO").GetString() ?? "",
                Name = properties.GetProperty("shapeName").GetString() ?? ""
            };

            var coordinates = geometry.GetProperty("coordinates");

            if (type == "Polygon")
            {
                province.Polygons.Add(ReadPolygon(coordinates));
            }
            else if (type == "MultiPolygon")
            {
                foreach (var polygon in coordinates.EnumerateArray())
                {
                    province.Polygons.Add(ReadPolygon(polygon));
                }
            }

            provinces.Add(province);
        }

        return provinces;
    }

    private static GeoPolygon ReadPolygon(JsonElement coordinates)
    {
        var polygon = new GeoPolygon();

        foreach (var ring in coordinates.EnumerateArray())
        {
            polygon.Rings.Add(ReadRing(ring));
        }

        return polygon;
    }

    private static List<GeoPoint> ReadRing(JsonElement ring)
    {
        var points = new List<GeoPoint>();

        foreach (var coordinate in ring.EnumerateArray())
        {
            points.Add(new GeoPoint
            {
                Longitude = coordinate[0].GetDouble(),
                Latitude = coordinate[1].GetDouble()
            });
        }

        return points;
    }
}