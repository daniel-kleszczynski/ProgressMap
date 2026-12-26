namespace ProgressMap.Models
{
    public class GeoPolygon
    {
        public List<List<GeoPoint>> Rings { get; set; } = new();
    }
}
