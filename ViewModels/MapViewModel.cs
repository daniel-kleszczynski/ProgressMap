using CommunityToolkit.Mvvm.ComponentModel;
using ProgressMap.Models;

namespace ProgressMap.ViewModels;

public partial class MapViewModel : ObservableObject
{
    public IReadOnlyList<City> Cities { get; }

    [ObservableProperty]
    private City? selectedCity;

    public MapViewModel(IReadOnlyList<City> cities)
    {
        Cities = cities;
    }
}