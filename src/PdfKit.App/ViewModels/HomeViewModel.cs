using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using PdfKit.App.Services;

namespace PdfKit.App.ViewModels;

/// <summary>Home screen: recent files list and About facts.</summary>
public sealed class HomeViewModel : ObservableObject
{
    public HomeViewModel()
    {
        ClearRecentCommand = new RelayCommand(ClearRecent);
    }

    public ObservableCollection<RecentFileViewModel> RecentFiles { get; } = new();

    public RelayCommand ClearRecentCommand { get; }

    public Visibility RecentVisibility => RecentFiles.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public Visibility EmptyRecentVisibility => RecentFiles.Count > 0 ? Visibility.Collapsed : Visibility.Visible;

    public void Refresh()
    {
        RecentFiles.Clear();
        foreach (var entry in RecentFilesService.Load())
            RecentFiles.Add(new RecentFileViewModel(entry));

        OnPropertyChanged(nameof(RecentVisibility));
        OnPropertyChanged(nameof(EmptyRecentVisibility));
    }

    private void ClearRecent()
    {
        RecentFilesService.Clear();
        Refresh();
    }

    public void RemoveRecent(string path)
    {
        RecentFilesService.Remove(path);
        Refresh();
    }
}
