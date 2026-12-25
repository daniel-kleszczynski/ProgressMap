namespace ProgressMap.Models;

public class City
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string ProvinceId { get; set; } = "";

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public int Population { get; set; }
}