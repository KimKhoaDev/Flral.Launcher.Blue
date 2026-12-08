namespace Flarial.Launcher.ViewModels;

public sealed class SettingsViewModel(MainWindowViewModel mainWindowViewModel) : ViewModelBase
{
    public SettingsGeneralViewModel SettingsGeneralViewModel { get; } = new(mainWindowViewModel);
    public SettingsVersionsViewModel SettingsVersionsViewModel { get; } = new();
    public SettingsLaunchViewModel SettingsLaunchViewModel { get; } = new();
    public SettingsAppearanceViewModel SettingsAppearanceViewModel { get; } = new();
    public SettingsNetworkViewModel SettingsNetworkViewModel { get; } = new(mainWindowViewModel);
    public SettingsToolsViewModel SettingsToolsViewModel { get; } = new(mainWindowViewModel);

    /// <summary>Resets every launcher tweak. The selected client build and custom DLL path are intentionally kept.</summary>
    public void ResetAll()
    {
        SettingsGeneralViewModel.Reset();
        SettingsLaunchViewModel.Reset();
        SettingsAppearanceViewModel.Reset();
        SettingsNetworkViewModel.Reset();
    }
}
