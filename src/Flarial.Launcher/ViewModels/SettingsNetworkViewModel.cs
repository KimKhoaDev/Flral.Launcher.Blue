using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia;
using Flarial.Launcher.Management;
using Flarial.Runtime.Core;
using Flarial.Runtime.Services;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;

namespace Flarial.Launcher.ViewModels;

public sealed partial class SettingsNetworkViewModel : ViewModelBase
{
    const string InvalidUrlMessage = "Enter a full http:// or https:// address. The previous value is still in use.";

    readonly MainWindowViewModel _mainWindowViewModel;
    readonly AppSettings _settings = ((App)Application.Current!).Settings;

    [Reactive] string _cdnServerError = string.Empty;
    [Reactive] string _apiServerError = string.Empty;
    [Reactive] string _downloadLinksError = string.Empty;
    [Reactive] string _userAgentError = string.Empty;
    [Reactive] string _clientAccessError = string.Empty;

    [Reactive] string _connectionStatus = "Not tested yet";
    [Reactive] bool _isTesting;

    static bool IsValidUrl(string? value) =>
        Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";

    public string CdnServerUrl
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!IsValidUrl(value)) { CdnServerError = InvalidUrlMessage; return; }

            CdnServerError = string.Empty;
            _settings.CdnServerUrl = value.Trim();
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string ApiServerUrl
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!IsValidUrl(value)) { ApiServerError = InvalidUrlMessage; return; }

            ApiServerError = string.Empty;
            _settings.ApiServerUrl = value.Trim();
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string DownloadLinksUrl
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!IsValidUrl(value)) { DownloadLinksError = InvalidUrlMessage; return; }

            DownloadLinksError = string.Empty;
            _settings.DownloadLinksUrl = value.Trim();
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string CustomUserAgent
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (string.IsNullOrWhiteSpace(value)) { UserAgentError = "User-Agent cannot be empty. The previous value is still in use."; return; }

            UserAgentError = string.Empty;
            _settings.CustomUserAgent = value.Trim();
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string ClientAccessToken
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.ClientAccessToken = value?.Trim() ?? string.Empty;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string ReleaseDllUrl
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!ValidateDllUrl(value)) return;

            _settings.ReleaseDllUrl = value?.Trim() ?? string.Empty;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string BetaDllUrl
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!ValidateDllUrl(value)) return;

            _settings.BetaDllUrl = value?.Trim() ?? string.Empty;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    public string AlphaDllUrl
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!ValidateDllUrl(value)) return;

            _settings.AlphaDllUrl = value?.Trim() ?? string.Empty;
            _settings.ApplyServerEndpoints();
        }
    } = string.Empty;

    bool ValidateDllUrl(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length > 0 && !IsValidUrl(trimmed))
        {
            ClientAccessError = "DLL URLs must be full http:// or https:// addresses. The previous value is still in use.";
            return false;
        }

        ClientAccessError = string.Empty;
        return true;
    }

    public bool AnalyticsEnabled
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _settings.AnalyticsEnabled = value;
            _settings.ApplyServerEndpoints();
        }
    }

    public ReactiveCommand<RxVoid, RxVoid> TestConnection { get; }
    public ReactiveCommand<RxVoid, RxVoid> ResetServers { get; }

    public SettingsNetworkViewModel(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;

        CdnServerUrl = _settings.CdnServerUrl;
        ApiServerUrl = _settings.ApiServerUrl;
        DownloadLinksUrl = _settings.DownloadLinksUrl;
        CustomUserAgent = _settings.CustomUserAgent;
        ClientAccessToken = _settings.ClientAccessToken;
        ReleaseDllUrl = _settings.ReleaseDllUrl;
        BetaDllUrl = _settings.BetaDllUrl;
        AlphaDllUrl = _settings.AlphaDllUrl;
        AnalyticsEnabled = _settings.AnalyticsEnabled;

        TestConnection = ReactiveCommand.CreateFromTask(OnTestConnectionAsync);
        ResetServers = ReactiveCommand.Create(OnResetServers);
    }

    async Task OnTestConnectionAsync()
    {
        IsTesting = true;
        ConnectionStatus = "Probing server...";

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var reachable = await FlarialLauncher.CanConnectAsync();
            stopwatch.Stop();
            ConnectionStatus = reachable ? $"Connected ({stopwatch.ElapsedMilliseconds} ms)" : "Unreachable";
        }
        catch { ConnectionStatus = "Connection failed"; }
        finally { IsTesting = false; }

        _mainWindowViewModel.Toast($"Connection test: {ConnectionStatus}");
    }

    void OnResetServers()
    {
        ServerEndpoints.Reset();
        CdnServerUrl = ServerEndpoints.DefaultCdnBaseUrl;
        ApiServerUrl = ServerEndpoints.DefaultApiBaseUrl;
        DownloadLinksUrl = ServerEndpoints.DefaultDownloadLinksUrl;
        CustomUserAgent = ServerEndpoints.DefaultUserAgent;
        ConnectionStatus = "Servers reset to defaults";
        _mainWindowViewModel.Toast("Servers reset to defaults");
    }

    public void Reset()
    {
        OnResetServers();
        ClientAccessToken = string.Empty;
        ReleaseDllUrl = string.Empty;
        BetaDllUrl = string.Empty;
        AlphaDllUrl = string.Empty;
        AnalyticsEnabled = false;
    }
}
