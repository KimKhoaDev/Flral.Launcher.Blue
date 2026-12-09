using System.ComponentModel;

namespace Flarial.Launcher.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    public SettingsGeneralViewModel SettingsGeneralViewModel { get; }
    public SettingsVersionsViewModel SettingsVersionsViewModel { get; }
    public SettingsLaunchViewModel SettingsLaunchViewModel { get; }
    public SettingsAppearanceViewModel SettingsAppearanceViewModel { get; }
    public SettingsNetworkViewModel SettingsNetworkViewModel { get; }
    public SettingsToolsViewModel SettingsToolsViewModel { get; }

    /// <summary>Adapter for the classic Configs page.</summary>
    public SettingsConfigsViewModel SettingsConfigsViewModel { get; }

    public SettingsViewModel(MainWindowViewModel mainWindowViewModel)
    {
        SettingsGeneralViewModel = new(mainWindowViewModel);
        SettingsVersionsViewModel = new();
        SettingsLaunchViewModel = new();
        SettingsAppearanceViewModel = new();
        SettingsNetworkViewModel = new(mainWindowViewModel);
        SettingsToolsViewModel = new(mainWindowViewModel);

        SettingsConfigsViewModel = new(
            mainWindowViewModel,
            SettingsGeneralViewModel,
            SettingsLaunchViewModel,
            SettingsAppearanceViewModel,
            SettingsNetworkViewModel,
            SettingsToolsViewModel);

        // The classic General page shows two options whose state lives in other view-models.
        ((INotifyPropertyChanged)SettingsLaunchViewModel).PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(SettingsLaunchViewModel.AutomaticUpdates))
                SettingsGeneralViewModel.NotifyForwardedChanged(nameof(SettingsGeneralViewModel.AutomaticUpdates));
        };

        ((INotifyPropertyChanged)SettingsAppearanceViewModel).PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(SettingsAppearanceViewModel.EffectsEnabled))
                SettingsGeneralViewModel.NotifyForwardedChanged(nameof(SettingsGeneralViewModel.PerformanceMode));
        };
    }

    /// <summary>Resets every launcher tweak. The selected client build and custom DLL path are intentionally kept.</summary>
    public void ResetAll()
    {
        SettingsGeneralViewModel.Reset();
        SettingsLaunchViewModel.Reset();
        SettingsAppearanceViewModel.Reset();
        SettingsNetworkViewModel.Reset();
    }
}
