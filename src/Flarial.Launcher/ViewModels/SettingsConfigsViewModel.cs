using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Flarial.Launcher.Management;
using Flarial.Runtime.Core;
using Flarial.Runtime.Services;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace Flarial.Launcher.ViewModels;

public sealed partial class SettingsConfigsViewModel : ViewModelBase
{
    readonly MainWindowViewModel _mainWindowViewModel;
    readonly AppSettings _settings = ((App)Application.Current!).Settings;

    public string CdnServerUrl
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.CdnServerUrl = value;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string ApiServerUrl
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.ApiServerUrl = value;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string DownloadLinksUrl
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.DownloadLinksUrl = value;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string CustomUserAgent
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.CustomUserAgent = value;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string CustomUsername
    {
        get => field;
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
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.CustomBadgeText = value;
            if (_mainWindowViewModel._account is { } account)
                account.Entitlement.Name = string.IsNullOrWhiteSpace(value) ? "Flarial+" : value;
        }
    } = string.Empty;

    public bool PromotionsEnabled
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.PromotionsEnabled = value;
            _settings.ApplyServerEndpoints();
        }
    }

    public bool AnalyticsEnabled
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.AnalyticsEnabled = value;
            _settings.ApplyServerEndpoints();
        }
    }

    public bool AutoCloseOnLaunch
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.AutoCloseOnLaunch = value;
        }
    }

    public bool MinimizeOnLaunch
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.MinimizeOnLaunch = value;
        }
    }

    public bool SkipBetaConfirmation
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.SkipBetaConfirmation = value;
        }
    }

    public bool BypassVersionCheck
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.BypassVersionCheck = value;
        }
    }

    public bool SkipClientUpdates
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.SkipClientUpdates = value;
        }
    }

    public string ActionStatus
    {
        get => field;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Ready";

    public ReactiveCommand<RxVoid, RxVoid> TestConnection { get; }
    public ReactiveCommand<RxVoid, RxVoid> ResetServers { get; }
    public ReactiveCommand<RxVoid, RxVoid> CheckUpdates { get; }
    public ReactiveCommand<RxVoid, RxVoid> ClearCache { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenConfigFile { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyDiagnostics { get; }

    public SettingsConfigsViewModel(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;
        LoadFromSettings();

        TestConnection = ReactiveCommand.CreateFromTask(OnTestConnectionAsync);
        ResetServers = ReactiveCommand.Create(OnResetServers);
        CheckUpdates = ReactiveCommand.CreateFromTask(OnCheckUpdatesAsync);
        ClearCache = ReactiveCommand.Create(OnClearCache);
        OpenConfigFile = ReactiveCommand.Create(OnOpenConfigFile);
        CopyDiagnostics = ReactiveCommand.Create(OnCopyDiagnostics);
    }

    void LoadFromSettings()
    {
        CdnServerUrl = _settings.CdnServerUrl;
        ApiServerUrl = _settings.ApiServerUrl;
        DownloadLinksUrl = _settings.DownloadLinksUrl;
        CustomUserAgent = _settings.CustomUserAgent;
        CustomUsername = _settings.CustomUsername;
        CustomBadgeText = _settings.CustomBadgeText;
        PromotionsEnabled = _settings.PromotionsEnabled;
        AnalyticsEnabled = _settings.AnalyticsEnabled;
        AutoCloseOnLaunch = _settings.AutoCloseOnLaunch;
        MinimizeOnLaunch = _settings.MinimizeOnLaunch;
        SkipBetaConfirmation = _settings.SkipBetaConfirmation;
        BypassVersionCheck = _settings.BypassVersionCheck;
        SkipClientUpdates = _settings.SkipClientUpdates;
    }

    async Task OnTestConnectionAsync()
    {
        ActionStatus = "Probing server...";
        var sw = Stopwatch.StartNew();
        try
        {
            var ok = await FlarialLauncher.CanConnectAsync();
            sw.Stop();
            ActionStatus = ok
                ? $"Connected ({sw.ElapsedMilliseconds} ms)"
                : "Unreachable";
        }
        catch
        {
            ActionStatus = "Connection failed";
        }
    }

    void OnResetServers()
    {
        ServerEndpoints.Reset();
        CdnServerUrl = ServerEndpoints.DefaultCdnBaseUrl;
        ApiServerUrl = ServerEndpoints.DefaultApiBaseUrl;
        DownloadLinksUrl = ServerEndpoints.DefaultDownloadLinksUrl;
        CustomUserAgent = ServerEndpoints.DefaultUserAgent;
        ActionStatus = "Servers reset to defaults";
    }

    async Task OnCheckUpdatesAsync()
    {
        ActionStatus = "Checking for updates...";
        try
        {
            var hasUpdate = await FlarialLauncher.CheckForUpdatesAsync();
            ActionStatus = hasUpdate ? "Update available!" : "Up to date";
        }
        catch
        {
            ActionStatus = "Update check failed";
        }
    }

    void OnClearCache()
    {
        var deleted = 0;
        string[] files = ["Flarial.Client.Release.dll", "Flarial.Client.Beta.dll", "Flarial.Client.Alpha.dll"];
        foreach (var file in files)
        {
            try
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                    deleted++;
                }
            }
            catch { }
        }
        ActionStatus = deleted > 0 ? $"Cleared {deleted} cached DLL(s)" : "No cached DLLs found";
    }

    void OnOpenConfigFile()
    {
        try
        {
            _settings.Set();
            Process.Start(new ProcessStartInfo(Path.GetFullPath("Flarial.Launcher.json")) { UseShellExecute = true });
            ActionStatus = "Opened Flarial.Launcher.json";
        }
        catch
        {
            ActionStatus = "Could not open config";
        }
    }

    void OnCopyDiagnostics()
    {
        try
        {
            var text = $"""
                Flarial Launcher v{FlarialLauncher.Version}
                OS: {Environment.OSVersion}
                Build: {_settings.BuildType}
                CDN: {ServerEndpoints.CdnBaseUrl}
                API: {ServerEndpoints.ApiBaseUrl}
                Links: {ServerEndpoints.DownloadLinksUrl}
                """;
            using var process = Process.Start(new ProcessStartInfo("clip.exe")
            {
                RedirectStandardInput = true,
                CreateNoWindow = true
            });
            if (process is not null)
            {
                process.StandardInput.Write(text);
                process.StandardInput.Close();
                process.WaitForExit();
                ActionStatus = "Diagnostics copied!";
                return;
            }
            ActionStatus = "Clipboard unavailable";
        }
        catch
        {
            ActionStatus = "Copy failed";
        }
    }
}
