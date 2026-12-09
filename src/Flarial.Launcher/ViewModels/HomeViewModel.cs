using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Flarial.Launcher.Dialogs.Metadata;
using Flarial.Launcher.Management;
using Flarial.Launcher.Models;
using Flarial.Launcher.Types;
using Flarial.Runtime.Core;
using Flarial.Runtime.Game;
using Flarial.Runtime.Identity;
using Flarial.Runtime.Versions;
using ReactiveUI;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;

namespace Flarial.Launcher.ViewModels;

public sealed partial class HomeViewModel : ViewModelBase, IProgress<int>
{
    [Reactive] bool _isLaunching = true;
    [Reactive] string _launcherStatus = "Connecting to services...";

    [Reactive] string _gameVersion = "0.0.0";
    [Reactive] IImmutableSolidColorBrush _gameVersionColor = Brushes.Gray;
    [Reactive] string _supportText = "Not installed";
    [Reactive] string _launcherVersion = $"v2 ~ {FlarialLauncher.Version}";

    [Reactive] string _buildName = string.Empty;
    [Reactive] bool _showBackgroundArt = true;
    [Reactive] string _launchCountText = "0";
    [Reactive] string _lastLaunchText = "Never";
    [Reactive] string _activityText = string.Empty;

    UnsupportedVersionDialog UnsupportedVersionDialog => field ??= new(_mainWindowViewModel.VersionRegistry);

    public AccountModel Account => _mainWindowViewModel._account;

    readonly MainWindowViewModel _mainWindowViewModel;
    readonly AppSettings _settings = ((App)Application.Current!).Settings;

    public ReactiveCommand<RxVoid, RxVoid> Launch { get; }
    public ReactiveCommand<RxVoid, RxVoid> CloseWindow { get; }
    public ReactiveCommand<RxVoid, RxVoid> MinimizeWindow { get; }

    public HomeViewModel(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;

        Launch = ReactiveCommand.CreateFromTask(OnLaunchAsync);
        CloseWindow = ReactiveCommand.Create(static () => MessageBus.Current.SendMessage(WindowStateArgs.Close));
        MinimizeWindow = ReactiveCommand.Create(static () => MessageBus.Current.SendMessage(WindowStateArgs.Minimize));

        // Progress reports ("... 37%") would flood the log, so only milestone messages are recorded.
        this.WhenAnyValue(static _ => _.LauncherStatus).Subscribe(static status =>
        {
            if (!status.EndsWith('%')) ActivityLog.Add(status);
        });

        Refresh();
    }

    static string GetBuildName(BuildType type) => type switch
    {
        BuildType.Release => "Release (v2)",
        BuildType.BetaV2 => "Beta (v2)",
        BuildType.AlphaV3 => "Alpha (v3)",
        BuildType.Custom => "Custom DLL",
        _ => type.ToString(),
    };

    /// <summary>Re-reads settings-backed values; called whenever the Play page is shown.</summary>
    public void Refresh()
    {
        BuildName = GetBuildName(_settings.BuildType);
        ShowBackgroundArt = _settings.ShowBackgroundArt;
        LaunchCountText = _settings.LaunchCount.ToString();

        try
        {
            LastLaunchText = _settings.LastLaunchUnixSeconds > 0
                ? DateTimeOffset.FromUnixTimeSeconds(_settings.LastLaunchUnixSeconds).ToLocalTime().ToString("MMM d, HH:mm")
                : "Never";
        }
        catch (ArgumentOutOfRangeException) { LastLaunchText = "Never"; }

        ActivityText = string.Join(Environment.NewLine, ActivityLog.Recent(4));
    }

    void RecordLaunch()
    {
        _settings.LaunchCount = _settings.LaunchCount < int.MaxValue ? _settings.LaunchCount + 1 : int.MaxValue;
        _settings.LastLaunchUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _settings.LastLaunchBuild = GetBuildName(_settings.BuildType);
        ActivityLog.Add($"Launched ({_settings.LastLaunchBuild}).");
    }

    async Task OnLaunchAsync()
    {
        IsLaunching = true;
        try
        {
            var path = _settings.CustomDllPath;
            var betaV2 = _settings.BuildType is BuildType.BetaV2;
            var alphaV3 = _settings.BuildType is BuildType.AlphaV3;
            var release = _settings.BuildType is BuildType.Release;

            FlarialClient? client = null;
            if (betaV2) client = FlarialClientBetaV2._;
            if (alphaV3) client = FlarialClientAlphaV3._;
            if (release) client = FlarialClientRelease._;

            if (!GamingServices.IsInstalled)
            {
                await GamingServicesMissingDialog._.ShowAsync();
                return;
            }

            var isRunning = Minecraft.IsRunning;
            var isInstalled = Minecraft.IsInstalled;

            if (isInstalled && !isRunning)
            {
                if (Minecraft.IsSideloaded)
                {
                    if (!await SideloadedBootstrapDialog._.ShowAsync())
                        return;
                }

                if (release && !_settings.BypassVersionCheck && !_mainWindowViewModel.VersionRegistry.IsSupported)
                {
                    await UnsupportedVersionDialog.ShowAsync();
                    return;
                }
            }
            else if (!isRunning)
            {
                await GameNotFoundDialog._.ShowAsync();
                return;
            }

            if (client is null)
            {
                ModificationLibrary library = new(path);

                if (!library.IsLoadable)
                {
                    await InvalidCustomDllDialog._.ShowAsync();
                    return;
                }

                LauncherStatus = "Launching the game...";
                if (!await Task.Run(library.Launch))
                {
                    await LaunchFailureDialog._.ShowAsync();
                    return;
                }

                RecordLaunch();
                return;
            }

            if (!_settings.SkipBetaConfirmation && alphaV3 && !await ClientAlphaV3ActiveDialog._.ShowAsync())
                return;

            if (!_settings.SkipBetaConfirmation && betaV2 && !await ClientBetaV2ActiveDialog._.ShowAsync())
                return;

            if (!_settings.SkipClientUpdates)
            {
                LauncherStatus = "Checking client update...";
                if (!await client.DownloadAsync(this))
                {
                    if (_settings.FallbackToRelease && (betaV2 || alphaV3))
                    {
                        client = FlarialClientRelease._;
                        LauncherStatus = "Beta unavailable, falling back to Release...";
                        if (!await client.DownloadAsync(this))
                        {
                            await ClientUpdateFailureDialog._.ShowAsync();
                            return;
                        }
                    }
                    else
                    {
                        await ClientUpdateFailureDialog._.ShowAsync();
                        return;
                    }
                }
            }

            if (FlarialClient.IsRunning)
            {
                await ClientAlreadyInjectedDialog._.ShowAsync();
                return;
            }

            if (_settings.LaunchDelaySeconds > 0)
            {
                var delay = Math.Clamp(_settings.LaunchDelaySeconds, 1, 15);
                LauncherStatus = $"Launching in {delay}s...";
                await Task.Delay(TimeSpan.FromSeconds(delay));
            }

            LauncherStatus = "Launching the client...";
            if (!await client.LaunchAsync())
            {
                await LaunchFailureDialog._.ShowAsync();
                return;
            }

            RecordLaunch();

            if (Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            {
                if (_settings.AutoCloseOnLaunch)
                    desktop.Shutdown();
                else if (_settings.MinimizeOnLaunch && desktop.MainWindow is { } window)
                    window.WindowState = Avalonia.Controls.WindowState.Minimized;
            }
        }
        finally
        {
            IsLaunching = false;
            LauncherStatus = "Ready!";
            Refresh();
        }
    }

    public void Report(int value) => LauncherStatus = $"Downloading client update... {value}%";

    public void OnPackageStatusChanged()
    {
        if (!Minecraft.IsInstalled)
        {
            GameVersion = "0.0.0";
            GameVersionColor = Brushes.Gray;
            SupportText = "Not installed";
            return;
        }

        var supported = _mainWindowViewModel.VersionRegistry.IsSupported;

        GameVersion = VersionRegistry.InstalledVersion;
        GameVersionColor = supported ? Brushes.DarkGreen : Brushes.DarkRed;
        SupportText = supported ? "Supported by Flarial" : "Unsupported version";
    }
}