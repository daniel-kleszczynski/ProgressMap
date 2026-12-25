using System.IO;
using System.Text.Json;
using ProgressMap.Models;

namespace ProgressMap.Services;

public static class CityLoader
{
    public static List<City> Load(string filePath)
    {
        string json = File.ReadAllText(filePath);

        using JsonDocument document = JsonDocument.Parse(json);

        var cities = new List<City>();

        foreach (var feature in document.RootElement
                     .GetProperty("features").EnumerateArray())
        {
            var properties = feature.GetProperty("properties");

            var coordinates = feature.GetProperty("geometry")
                                     .GetProperty("coordinates");

            cities.Add(new City
            {
                Id = properties.GetProperty("id").GetString() ?? "",
                Name = properties.GetProperty("name").GetString() ?? "",
                ProvinceId = properties.GetProperty("provinceId")
                                       .GetString() ?? "",
                Population = properties.GetProperty("population")
                                       .GetInt32(),

                Longitude = coordinates[0].GetDouble(),
                Latitude = coordinates[1].GetDouble()
            });
        }

        return cities;
    }
}