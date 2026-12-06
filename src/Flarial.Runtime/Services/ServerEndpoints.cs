using System;

namespace Flarial.Runtime.Services;

public static class ServerEndpoints
{
    public const string DefaultCdnBaseUrl = "https://cdn.flarial.xyz";
    public const string DefaultApiBaseUrl = "https://api.flarial.xyz";
    public const string DefaultDownloadLinksUrl = "https://cdn.jsdelivr.net/gh/MinecraftBedrockArchiver/GdkLinks@latest/urls.min.json";
    public const string DefaultUserAgent = "Samsung Smart Fridge";

    public static string CdnBaseUrl
    {
        get;
        set => field = Normalize(value, DefaultCdnBaseUrl);
    } = DefaultCdnBaseUrl;

    public static string ApiBaseUrl
    {
        get;
        set => field = Normalize(value, DefaultApiBaseUrl);
    } = DefaultApiBaseUrl;

    public static string DownloadLinksUrl
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultDownloadLinksUrl : value.Trim();
    } = DefaultDownloadLinksUrl;

    public static bool PromotionsEnabled { get; set; } = true;

    public static bool AnalyticsEnabled { get; set; } = false;

    public static string CustomUserAgent
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? DefaultUserAgent : value.Trim();
    } = DefaultUserAgent;

    public static void Apply(string? cdnBaseUrl, string? apiBaseUrl, string? downloadLinksUrl, bool promotionsEnabled, bool analyticsEnabled, string? customUserAgent = null)
    {
        CdnBaseUrl = cdnBaseUrl ?? DefaultCdnBaseUrl;
        ApiBaseUrl = apiBaseUrl ?? DefaultApiBaseUrl;
        DownloadLinksUrl = downloadLinksUrl ?? DefaultDownloadLinksUrl;
        PromotionsEnabled = promotionsEnabled;
        AnalyticsEnabled = analyticsEnabled;
        CustomUserAgent = customUserAgent ?? DefaultUserAgent;
    }

    public static void Reset() =>
        Apply(DefaultCdnBaseUrl, DefaultApiBaseUrl, DefaultDownloadLinksUrl, true, false, DefaultUserAgent);

    static string Normalize(string? url, string fallback)
    {
        if (string.IsNullOrWhiteSpace(url)) return fallback;
        var trimmed = url.Trim().TrimEnd('/');
        return Uri.TryCreate(trimmed, UriKind.Absolute, out _) ? trimmed : fallback;
    }
}
