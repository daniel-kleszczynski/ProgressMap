using CommunityToolkit.Mvvm.ComponentModel;
using ProgressMap.Models;

namespace ProgressMap.ViewModels;

public partial class MapViewModel : ObservableObject
{
    public IReadOnlyList<City> Cities { get; }

    public IReadOnlyList<Province> Provinces { get; }
    public IReadOnlyDictionary<string, CityProgress> CityProgress { get; }

    [ObservableProperty]
    private City? selectedCity;

    public MapViewModel(
        IReadOnlyList<City> cities,
        IReadOnlyList<Province> provinces)
    {
        Cities = cities;
        Provinces = provinces;

        CityProgress = cities.ToDictionary(
        city => city.Id,
        city => new CityProgress
        {
            CityId = city.Id,
            CurrentPoints = 36,
            RequiredPoints = 345
        });
    }
}