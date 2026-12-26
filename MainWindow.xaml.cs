using ProgressMap.Services;
using ProgressMap.ViewModels;
using System.Windows;

namespace ProgressMap
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            var polishCities = CityLoader.Load("Data/Poland_Cities.json");
            var polishProvinces = ProvinceLoader.Load("Data/Poland_Provinces.json");

            DataContext = new MapViewModel(polishCities, polishProvinces);
        }
    }
}