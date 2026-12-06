namespace Flarial.Launcher.ViewModels;

public sealed class SettingsViewModel(MainWindowViewModel mainWindowViewModel) : ViewModelBase
{
    public SettingsConfigsViewModel SettingsConfigsViewModel { get; } = new(mainWindowViewModel);
    public SettingsVersionsViewModel SettingsVersionsViewModel { get; } = new();
    public SettingsGeneralViewModel SettingsGeneralViewModel { get; } = new(mainWindowViewModel);
}