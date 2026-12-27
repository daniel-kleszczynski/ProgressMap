namespace ProgressMap.Models;

public class CityProgress
{
    public string CityId { get; set; } = "";

    public int CurrentPoints { get; set; }

    public int RequiredPoints { get; set; }

    public double Percentage =>
        RequiredPoints > 0
            ? Math.Clamp(
                (double)CurrentPoints / RequiredPoints * 100,
                0,
                100)
            : 0;
}