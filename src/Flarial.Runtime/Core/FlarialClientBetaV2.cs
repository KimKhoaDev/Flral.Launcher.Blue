using Flarial.Runtime.Services;

namespace Flarial.Runtime.Core;

public sealed class FlarialClientBetaV2 : FlarialClient.Private<FlarialClientBetaV2>
{
    private protected override string HashName => "commitHash";
    private protected override string FileName => "Flarial.Client.Beta.dll";
    private protected override string DownloadUri => $"{ServerEndpoints.ApiBaseUrl}/api/v2/beta/dll";
    private protected override string? OverrideDownloadUri => ClientAccess.BetaDllUrl;
    private protected override string HashesUri => $"{ServerEndpoints.ApiBaseUrl}/api/v2/beta/dll/hash";
}