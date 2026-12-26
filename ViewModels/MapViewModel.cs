using CommunityToolkit.Mvvm.ComponentModel;
using ProgressMap.Models;

namespace ProgressMap.ViewModels;

public partial class MapViewModel : ObservableObject
{
    public IReadOnlyList<City> Cities { get; }

    public IReadOnlyList<Province> Provinces { get; }

    [ObservableProperty]
    private City? selectedCity;

    public MapViewModel(
        IReadOnlyList<City> cities,
        IReadOnlyList<Province> provinces)
    {
        Cities = cities;
        Provinces = provinces;
    }
}