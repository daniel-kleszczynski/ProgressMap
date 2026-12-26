namespace ProgressMap.Models;

public class Province
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<GeoPolygon> Polygons { get; set; } = new();
}