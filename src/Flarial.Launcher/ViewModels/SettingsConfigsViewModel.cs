using System;
using System.ComponentModel;
using Flarial.Launcher.Types;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace Flarial.Launcher.ViewModels;

/// <summary>
/// Data context of the classic Configs page. It owns no state: every property forwards to the
/// view-model that holds it, so all interface styles always show the same values.
/// </summary>
public sealed class SettingsConfigsViewModel : ViewModelBase
{
    readonly MainWindowViewModel _main;
    readonly SettingsGeneralViewModel _general;
    readonly SettingsLaunchViewModel _launch;
    readonly SettingsAppearanceViewModel _appearance;
    readonly SettingsNetworkViewModel _network;
    readonly SettingsToolsViewModel _tools;

    public SettingsConfigsViewModel(
        MainWindowViewModel main,
        SettingsGeneralViewModel general,
        SettingsLaunchViewModel launch,
        SettingsAppearanceViewModel appearance,
        SettingsNetworkViewModel network,
        SettingsToolsViewModel tools)
    {
        _main = main;
        _general = general;
        _launch = launch;
        _appearance = appearance;
        _network = network;
        _tools = tools;

        // The names match, so a change on the owning view-model refreshes the same-named property here.
        foreach (var source in new INotifyPropertyChanged[] { _general, _launch, _appearance, _network, _main })
            source.PropertyChanged += OnSourceChanged;

        SwitchToSidebar = ReactiveCommand.Create(() => _appearance.RequestInterface(InterfaceStyle.Sidebar));
        SwitchToMenu = ReactiveCommand.Create(() => _appearance.RequestInterface(InterfaceStyle.Menu));
    }

    void OnSourceChanged(object? sender, PropertyChangedEventArgs e)
    {
        var name = e.PropertyName;
        if (name is null) return;

        if (name is nameof(SettingsAppearanceViewModel.WindowOpacityPercent)) name = nameof(WindowOpacity);
        else if (name is nameof(MainWindowViewModel.LastAction)) name = nameof(ActionStatus);

        this.RaisePropertyChanged(name);
    }

    public string ActionStatus => string.IsNullOrEmpty(_main.LastAction) ? "Ready" : _main.LastAction;

    // Profile
    public string CustomUsername { get => _general.CustomUsername; set => _general.CustomUsername = value; }
    public string CustomBadgeText { get => _general.CustomBadgeText; set => _general.CustomBadgeText = value; }

    // Window
    public bool AlwaysOnTop { get => _appearance.AlwaysOnTop; set => _appearance.AlwaysOnTop = value; }
    public bool PromotionsEnabled { get => _appearance.PromotionsEnabled; set => _appearance.PromotionsEnabled = value; }

    public double WindowOpacity
    {
        get => _appearance.WindowOpacityPercent / 100.0;
        set => _appearance.WindowOpacityPercent = (int)Math.Round(value * 100);
    }

    // Launch
    public bool AutoCloseOnLaunch { get => _launch.AutoCloseOnLaunch; set => _launch.AutoCloseOnLaunch = value; }
    public bool MinimizeOnLaunch { get => _launch.MinimizeOnLaunch; set => _launch.MinimizeOnLaunch = value; }
    public bool SkipBetaConfirmation { get => _launch.SkipBetaConfirmation; set => _launch.SkipBetaConfirmation = value; }
    public bool BypassVersionCheck { get => _launch.BypassVersionCheck; set => _launch.BypassVersionCheck = value; }
    public bool SkipClientUpdates { get => _launch.SkipClientUpdates; set => _launch.SkipClientUpdates = value; }
    public bool FallbackToRelease { get => _launch.FallbackToRelease; set => _launch.FallbackToRelease = value; }
    public int LaunchDelaySeconds { get => _launch.LaunchDelaySeconds; set => _launch.LaunchDelaySeconds = value; }

    // Network
    public string CdnServerUrl { get => _network.CdnServerUrl; set => _network.CdnServerUrl = value; }
    public string ApiServerUrl { get => _network.ApiServerUrl; set => _network.ApiServerUrl = value; }
    public string DownloadLinksUrl { get => _network.DownloadLinksUrl; set => _network.DownloadLinksUrl = value; }
    public string CustomUserAgent { get => _network.CustomUserAgent; set => _network.CustomUserAgent = value; }
    public bool AnalyticsEnabled { get => _network.AnalyticsEnabled; set => _network.AnalyticsEnabled = value; }

    // Commands
    public ReactiveCommand<RxVoid, RxVoid> TestConnection => _network.TestConnection;
    public ReactiveCommand<RxVoid, RxVoid> ResetServers => _network.ResetServers;
    public ReactiveCommand<RxVoid, RxVoid> CheckUpdates => _tools.CheckUpdates;
    public ReactiveCommand<RxVoid, RxVoid> ClearCache => _tools.ClearCache;
    public ReactiveCommand<RxVoid, RxVoid> OpenConfigFile => _tools.OpenConfigFile;
    public ReactiveCommand<RxVoid, RxVoid> CopyDiagnostics => _tools.CopyDiagnostics;
    public ReactiveCommand<RxVoid, RxVoid> LaunchVanilla => _tools.LaunchVanilla;
    public ReactiveCommand<RxVoid, RxVoid> OpenMinecraftData => _general.OpenMinecraftData;
    public ReactiveCommand<RxVoid, RxVoid> ResetAll => _tools.ResetAll;

    public ReactiveCommand<RxVoid, RxVoid> SwitchToSidebar { get; }
    public ReactiveCommand<RxVoid, RxVoid> SwitchToMenu { get; }
}
