using CommunityToolkit.Mvvm.ComponentModel;

namespace ProgressMap.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string title = "Kingdom Progress";
}