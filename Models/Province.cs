namespace ProgressMap.Models;

public class Province
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<List<GeoPoint>> Polygons { get; set; } = new();
}