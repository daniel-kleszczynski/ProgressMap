using CommunityToolkit.Mvvm.ComponentModel;

namespace KingdomProgress.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string title = "Kingdom Progress";
}