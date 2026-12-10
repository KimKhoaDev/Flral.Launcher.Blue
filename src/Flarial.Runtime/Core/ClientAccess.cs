namespace Flarial.Runtime.Core;

/// <summary>
/// Launcher-supplied overrides for client delivery. Empty values mean "use the
/// built-in channel endpoint", so a plain install behaves exactly as before.
/// </summary>
public static class ClientAccess
{
    public static string? AccessToken { get; private set; }

    public static string? ReleaseDllUrl { get; private set; }

    public static string? BetaDllUrl { get; private set; }

    public static string? AlphaDllUrl { get; private set; }

    public static void Apply(string? accessToken, string? releaseDllUrl, string? betaDllUrl, string? alphaDllUrl)
    {
        AccessToken = Normalize(accessToken);
        ReleaseDllUrl = Normalize(releaseDllUrl);
        BetaDllUrl = Normalize(betaDllUrl);
        AlphaDllUrl = Normalize(alphaDllUrl);
    }

    public static void Reset() => Apply(null, null, null, null);

    static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length is 0 ? null : trimmed;
    }
}
