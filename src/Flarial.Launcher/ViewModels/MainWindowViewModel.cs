using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using Flarial.Launcher.Dialogs.Metadata;
using Flarial.Launcher.Management;
using Flarial.Launcher.Models;
using Flarial.Launcher.Types;
using Flarial.Runtime.Core;
using Flarial.Runtime.Game;
using Flarial.Runtime.Versions;
using ReactiveUI;
using ReactiveUI.Primitives;
using Windows.Management.Deployment;

namespace Flarial.Launcher.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase, IProgress<int>, IProgress<DeploymentProgress>
{
    readonly SemaphoreSlim _semaphore = new(1, 1);

    public MessageBoxViewModel? CurrentDialog
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public PageTransitions CurrentPageId
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = PageTransitions.HomePage;

    public string CurrentTitle
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    public string CurrentSubtitle
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    public bool IsHomePage => CurrentPageId is PageTransitions.HomePage;
    public bool IsVersionsPage => CurrentPageId is PageTransitions.VersionsPage;
    public bool IsGeneralPage => CurrentPageId is PageTransitions.GeneralPage;
    public bool IsLaunchPage => CurrentPageId is PageTransitions.LaunchPage;
    public bool IsAppearancePage => CurrentPageId is PageTransitions.AppearancePage;
    public bool IsNetworkPage => CurrentPageId is PageTransitions.NetworkPage;
    public bool IsToolsPage => CurrentPageId is PageTransitions.ToolsPage;

    public string LastAction
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    public string LauncherVersion { get; } = $"v2 ~ {FlarialLauncher.Version}";

    public AccountModel Account => _account;

    public ReactiveCommand<RxVoid, RxVoid> CloseWindow { get; }
    public ReactiveCommand<RxVoid, RxVoid> MinimizeWindow { get; }

    public HomeViewModel HomeViewModel { get; }
    public SettingsViewModel SettingsViewModel { get; }
    public NotificationAreaViewModel NotificationArea { get; }
    public VersionRegistry VersionRegistry { get; private set; }

    internal readonly AccountModel _account;
    readonly AppSettings _settings = ((App)Application.Current!).Settings;

    public MainWindowViewModel()
    {
        HomeViewModel = new HomeViewModel(this);
        SettingsViewModel = new SettingsViewModel(this);
        NotificationArea = new NotificationAreaViewModel();

        CloseWindow = ReactiveCommand.Create(static () => MessageBus.Current.SendMessage(WindowStateArgs.Close));
        MinimizeWindow = ReactiveCommand.Create(static () => MessageBus.Current.SendMessage(WindowStateArgs.Minimize));

        _account = new();
        if (!string.IsNullOrWhiteSpace(_settings.CustomUsername))
            _account.Username = _settings.CustomUsername;
        if (!string.IsNullOrWhiteSpace(_settings.CustomBadgeText))
            _account.Entitlement.Name = _settings.CustomBadgeText;
        VersionRegistry = null!;

        OnNavigate(PageTransitions.HomePage);
        MessageBus.Current.Listen<PageTransitions>().Subscribe(OnNavigate);
    }

    void OnNavigate(PageTransitions page)
    {
        CurrentPageId = page;

        (CurrentTitle, CurrentSubtitle) = page switch
        {
            PageTransitions.VersionsPage => ("Versions", "Install and manage Minecraft versions"),
            PageTransitions.GeneralPage => ("General", "Profile, client build and folders"),
            PageTransitions.LaunchPage => ("Launch", "How and when the client starts"),
            PageTransitions.AppearancePage => ("Appearance", "Window, effects and notifications"),
            PageTransitions.NetworkPage => ("Network", "Servers, user agent and privacy"),
            PageTransitions.ToolsPage => ("Tools", "Diagnostics, maintenance and about"),
            _ => ("Play", "Launch Flarial Client"),
        };

        // Pages are created once and only shown or hidden, so no page is torn down while it is still bound.
        this.RaisePropertyChanged(nameof(IsHomePage));
        this.RaisePropertyChanged(nameof(IsVersionsPage));
        this.RaisePropertyChanged(nameof(IsGeneralPage));
        this.RaisePropertyChanged(nameof(IsLaunchPage));
        this.RaisePropertyChanged(nameof(IsAppearancePage));
        this.RaisePropertyChanged(nameof(IsNetworkPage));
        this.RaisePropertyChanged(nameof(IsToolsPage));

        if (page is PageTransitions.HomePage) HomeViewModel.Refresh();
        else if (page is PageTransitions.VersionsPage) SettingsViewModel.SettingsVersionsViewModel.RefreshFilter();
        else if (page is PageTransitions.ToolsPage) SettingsViewModel.SettingsToolsViewModel.RefreshStatus();
    }

    /// <summary>Shows a short in-app notification (when notifications are enabled) and records it in the activity log.</summary>
    public void Toast(string message)
    {
        ActivityLog.Add(message);
        Dispatcher.UIThread.Post(() => LastAction = message);
        if (!_settings.ShowToasts) return;
        Dispatcher.UIThread.Post(() => NotificationArea.Add(message), DispatcherPriority.Background);
    }

    public async Task<string> ShowMessageBoxAsync(string title, string message, IEnumerable<string> buttons)
    {
        await _semaphore.WaitAsync(); try
        {
            try
            {
                CurrentDialog = new(title, message, buttons);
                return await CurrentDialog.Result;
            }
            finally { CurrentDialog = null; }
        }
        finally { _semaphore.Release(); }
    }

    public void Report(int value)
    {
        HomeViewModel.LauncherStatus = $"Downloading launcher update... {value}%";
    }

    public void Report(DeploymentProgress value)
    {
        HomeViewModel.LauncherStatus = $"Installing launcher update... {value.percentage}%";
    }

    async Task LoginWithAccountAsync()
    {
        HomeViewModel.LauncherStatus = "Logging into services...";
        await SettingsViewModel.SettingsGeneralViewModel.LoginAsync();
        SettingsViewModel.SettingsGeneralViewModel.LoginActive = false;
    }

    bool _started;

    public async void OnLoaded()
    {
        // Every interface style raises Loaded; the startup work must only run once per process.
        if (_started) return;
        _started = true;

        var connectTask = FlarialLauncher.CanConnectAsync();
        var updateTask = FlarialLauncher.CheckForUpdatesAsync();
        var registryTask = VersionRegistry.GetAsync();

        ActivityLog.Add("Launcher started.");

        if (!await connectTask)
        {
            ActivityLog.Add("Could not reach the server.");
            await ConnectionFailureDialog._.ShowAsync();
            Environment.Exit(1);
            return;
        }

        if (await updateTask && (_settings.AutomaticUpdates || await LauncherUpdateAvailableDialog._.ShowAsync()))
        {
            HomeViewModel.LauncherStatus = "Downloading launcher update...";
            await FlarialLauncher.UpdateAsync(this);
            return;
        }

        var loginWithAccountTask = LoginWithAccountAsync();
        VersionRegistry = await registryTask;

        _ = Task.Run(() =>
        {
            List<VersionItemViewModel> items = [];
            foreach (var version in VersionRegistry)
                items.Add(new(this, version));

            Dispatcher.UIThread.Post(() =>
            {
                SettingsViewModel.SettingsVersionsViewModel.Versions.AddRange(items);
            }, DispatcherPriority.Background);
        });

        HomeViewModel.OnPackageStatusChanged();
        Minecraft.PackageStatusChanged += HomeViewModel.OnPackageStatusChanged;

        await loginWithAccountTask;

        HomeViewModel.LauncherStatus = "Ready!";
        HomeViewModel.IsLaunching = false;
    }
}