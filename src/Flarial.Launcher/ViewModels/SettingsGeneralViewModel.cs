using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Flarial.Launcher.Controls.SegmentedBar;
using Flarial.Launcher.Management;
using Flarial.Launcher.Models;
using Flarial.Runtime.Identity;
using Flarial.Runtime.Unmanaged;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;
using static System.Environment;
using static System.Environment.SpecialFolder;

namespace Flarial.Launcher.ViewModels;

public sealed partial class SettingsGeneralViewModel : ViewModelBase
{
    [Reactive] string? _customDllPath = null;
    [Reactive] bool _customDllSelected = false;

    [Reactive] bool _loginActive = true;
    [Reactive] bool _loginAvailable = false;
    [Reactive] bool _accountAvailable = true;

    public AvaloniaList<SegmentItem> BuildTypes { get; }
    public AccountModel Account => _mainWindowViewModel._account;

    readonly SegmentItem _customItem = new()
    {
        Title = "Custom",
        Tag = BuildType.Custom
    };

    readonly SegmentItem _releaseItem = new()
    {
        Title = "Release (v2)",
        Tag = BuildType.Release
    };

    readonly SegmentItem _betaV2Item = new()
    {
        Title = "Beta (v2)",
        IsEnabled = true,
        Tag = BuildType.BetaV2,
    };

    readonly SegmentItem _alphaV3Item = new()
    {
        Title = "Alpha (v3)",
        IsEnabled = true,
        Tag = BuildType.AlphaV3,
    };

    internal bool HasBetaAccess
    {
        get;
        set
        {
            field = value;
            _betaV2Item.IsEnabled = true;
            _alphaV3Item.IsEnabled = true;
        }
    }

    public SegmentItem? SelectedBuild
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            OnBuildChanged(field);
        }
    }

    public string CustomUsername
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.CustomUsername = value;
            if (_mainWindowViewModel._account is { } account)
                account.Username = string.IsNullOrWhiteSpace(value) ? "Player" : value;
        }
    } = string.Empty;

    public string CustomBadgeText
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.CustomBadgeText = value;
            if (_mainWindowViewModel._account is { } account)
                account.Entitlement.Name = string.IsNullOrWhiteSpace(value) ? "Flarial+" : value;
        }
    } = string.Empty;

    public bool AutomaticUpdates
    {
        get => _mainWindowViewModel.SettingsViewModel.SettingsLaunchViewModel.AutomaticUpdates;
        set
        {
            _mainWindowViewModel.SettingsViewModel.SettingsLaunchViewModel.AutomaticUpdates = value;
            this.RaisePropertyChanged();
        }
    }

    public bool PerformanceMode
    {
        get => !_mainWindowViewModel.SettingsViewModel.SettingsAppearanceViewModel.EffectsEnabled;
        set
        {
            _mainWindowViewModel.SettingsViewModel.SettingsAppearanceViewModel.EffectsEnabled = !value;
            this.RaisePropertyChanged();
        }
    }

    internal void NotifyForwardedChanged(string name) => this.RaisePropertyChanged(name);

    static readonly FilePickerOpenOptions s_options = new()
    {
        FileTypeFilter = [new("Dynamic Link Libraries") { Patterns = ["*.dll"] }]
    };

    public ReactiveCommand<RxVoid, RxVoid> Open { get; }
    public ReactiveCommand<RxVoid, RxVoid> Login { get; }
    public ReactiveCommand<RxVoid, RxVoid> Logout { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenClientV2Folder { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenClientV3Folder { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenLauncherFolder { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenMinecraftData { get; }

    async Task OnOpenAsync()
    {
        var application = Application.Current!;
        var lifetime = (IClassicDesktopStyleApplicationLifetime)application.ApplicationLifetime!;
        var files = await lifetime.MainWindow!.StorageProvider.OpenFilePickerAsync(s_options);

        if (files.Any())
        {
            var path = files[0].TryGetLocalPath()!;
            CustomDllPath = _settings.CustomDllPath = path;
        }
    }

    void OnOpenLauncherFolder() => NativeMethods.ShellExecute(".");

    void OnOpenClientV2Folder()
    {
        var directory = Directory.CreateDirectory(@"..\Client");
        NativeMethods.ShellExecute(directory.FullName);
    }

    static readonly string s_alpha = Path.Combine(GetFolderPath(ApplicationData), "flarial");

    void OnOpenClientV3Folder()
    {
        var directory = Directory.CreateDirectory(s_alpha);
        NativeMethods.ShellExecute(directory.FullName);
    }

    void OnOpenMinecraftData()
    {
        try
        {
            var localAppData = GetFolderPath(LocalApplicationData);
            var comMojang = Path.Combine(localAppData, "Packages", "Microsoft.MinecraftUWP_8wekyb3d8bbwe", "LocalState", "games", "com.mojang");
            NativeMethods.ShellExecute(Directory.Exists(comMojang) ? comMojang : localAppData);
        }
        catch { _mainWindowViewModel.Toast("Could not open the Minecraft folder"); }
    }

    readonly AppSettings _settings;
    readonly MainWindowViewModel _mainWindowViewModel;

    public SettingsGeneralViewModel(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;
        _settings = ((App)Application.Current!).Settings;

        BuildTypes = [_releaseItem, _customItem, _betaV2Item, _alphaV3Item];

        switch (_settings.BuildType)
        {
            case BuildType.BetaV2:
                SelectedBuild = _betaV2Item;
                break;

            case BuildType.AlphaV3:
                SelectedBuild = _alphaV3Item;
                break;

            case BuildType.Release:
                SelectedBuild = _releaseItem;
                break;

            case BuildType.Custom:
                SelectedBuild = _customItem;
                CustomDllSelected = true;
                break;
        }

        CustomDllPath = _settings.CustomDllPath;

        Open = ReactiveCommand.CreateFromTask(OnOpenAsync);
        Login = ReactiveCommand.CreateFromTask(OnLoginAsync);
        Logout = ReactiveCommand.CreateFromTask(OnLogoutAsync);
        OpenClientV2Folder = ReactiveCommand.Create(OnOpenClientV2Folder);
        OpenClientV3Folder = ReactiveCommand.Create(OnOpenClientV3Folder);
        OpenLauncherFolder = ReactiveCommand.Create(OnOpenLauncherFolder);
        OpenMinecraftData = ReactiveCommand.Create(OnOpenMinecraftData);

        CustomUsername = _settings.CustomUsername;
        CustomBadgeText = _settings.CustomBadgeText;
    }

    public void Reset()
    {
        CustomUsername = "Player";
        CustomBadgeText = "Flarial+";
    }

    async Task OnLoginAsync()
    {
        LoginAvailable = false;

        if (!await AccountManager.AuthenticateAsync())
        {
            await OnLogoutAsync();
            return;
        }

        await LoginAsync();
    }

    internal async Task LoginAsync()
    {
        LoginAvailable = false;
        HasBetaAccess = true;
        AccountAvailable = true;

        if (await AccountManager.LoginAsync() is { } account)
            Account.Login(account);
    }

    async Task OnLogoutAsync()
    {
        HasBetaAccess = false;
        AccountManager.Logout();

        Account.Logout();
        LoginAvailable = true;
        AccountAvailable = false;
    }

    private void OnBuildChanged(SegmentItem? item)
    {
        if (item == null) return;
        var buildType = (BuildType)item.Tag!;

        _settings.BuildType = buildType;
        CustomDllSelected = buildType is BuildType.Custom;
    }
}