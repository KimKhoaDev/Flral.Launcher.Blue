using System;
using System.IO;
using System.Reflection;
using System.Text.Json.Serialization;
using Flarial.Runtime.Core;
using Flarial.Runtime.Services;

using Flarial.Launcher.Types;

namespace Flarial.Launcher.Management;

[JsonConverter(typeof(JsonStringEnumConverter<BuildType>))]
public enum BuildType { Release, Custom, BetaV2, AlphaV3 }

public sealed class AppSettings
{
    public bool AutomaticUpdates { get; set; } = true;

    public bool PerformanceMode { get; set; } = false;

    public BuildType BuildType { get; set; } = BuildType.Release;

    public string CdnServerUrl { get; set; } = ServerEndpoints.DefaultCdnBaseUrl;

    public string ApiServerUrl { get; set; } = ServerEndpoints.DefaultApiBaseUrl;

    public string DownloadLinksUrl { get; set; } = ServerEndpoints.DefaultDownloadLinksUrl;

    public string CustomUsername { get; set; } = "Player";

    public string CustomBadgeText { get; set; } = "Flarial+";

    public string CustomUserAgent { get; set; } = ServerEndpoints.DefaultUserAgent;

    public string ClientAccessToken { get; set; } = string.Empty;

    public string ReleaseDllUrl { get; set; } = string.Empty;

    public string BetaDllUrl { get; set; } = string.Empty;

    public string AlphaDllUrl { get; set; } = string.Empty;

    public bool PromotionsEnabled { get; set; } = true;

    public bool AnalyticsEnabled { get; set; } = false;

    public bool AutoCloseOnLaunch { get; set; } = false;

    public bool MinimizeOnLaunch { get; set; } = false;

    public bool SkipBetaConfirmation { get; set; } = false;

    public bool BypassVersionCheck { get; set; } = false;

    public bool SkipClientUpdates { get; set; } = false;

    public bool AlwaysOnTop { get; set; } = false;

    public double WindowOpacity { get; set; } = 1.0;

    public int LaunchDelaySeconds { get; set; } = 0;

    public bool FallbackToRelease { get; set; } = true;

    public InterfaceStyle InterfaceStyle { get; set; } = InterfaceStyle.Sidebar;

    public string HeadSkinPath { get; set; } = string.Empty;

    public bool ShowBackgroundArt { get; set; } = true;

    public bool ShowToasts { get; set; } = true;

    public int LaunchCount { get; set; } = 0;

    public long LastLaunchUnixSeconds { get; set; } = 0;

    public string LastLaunchBuild { get; set; } = string.Empty;

    internal void ApplyServerEndpoints()
    {
        ServerEndpoints.Apply(CdnServerUrl, ApiServerUrl, DownloadLinksUrl, PromotionsEnabled, AnalyticsEnabled, CustomUserAgent);
        ClientAccess.Apply(ClientAccessToken, ReleaseDllUrl, BetaDllUrl, AlphaDllUrl);
    }

    public string? CustomDllPath
    {
        get;
        set
        {
            if (value is null) field = value;
            else field = Path.GetFullPath(value);
        }
    }

    internal static AppSettings Get()
    {
        try
        {
            using var stream = File.OpenRead("Flarial.Launcher.json");
            return JsonService.Default.Read<AppSettings>(stream);
        }
        catch { return new(); }
    }

    internal void Set()
    {
        using var stream = File.Create("Flarial.Launcher.json");
        JsonService.Default.Write(stream, this);
    }
}