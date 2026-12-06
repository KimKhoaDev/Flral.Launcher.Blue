using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using Flarial.Launcher.Dialogs.Metadata;
using Flarial.Launcher.Management;
using Flarial.Launcher.Models;
using Flarial.Runtime.Core;
using Flarial.Runtime.Game;
using Flarial.Runtime.Versions;
using ReactiveUI;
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

        _account = new();
        if (!string.IsNullOrWhiteSpace(_settings.CustomUsername))
            _account.Username = _settings.CustomUsername;
        if (!string.IsNullOrWhiteSpace(_settings.CustomBadgeText))
            _account.Entitlement.Name = _settings.CustomBadgeText;
        VersionRegistry = null!;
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

    public async void OnLoaded()
    {
        var connectTask = FlarialLauncher.CanConnectAsync();
        var updateTask = FlarialLauncher.CheckForUpdatesAsync();
        var registryTask = VersionRegistry.GetAsync();

        if (!await connectTask)
        {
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
            var items = new VersionItemViewModel[VersionRegistry.Count];
            var index = 0;
            foreach (var version in VersionRegistry)
                items[index++] = new(this, version);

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