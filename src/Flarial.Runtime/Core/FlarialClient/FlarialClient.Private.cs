using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Flarial.Runtime.Identity;
using Flarial.Runtime.Services;
using Flarial.Runtime.Unmanaged;
using static Windows.Win32.PInvoke;
using static Windows.Win32.System.LibraryLoader.LOAD_LIBRARY_FLAGS;

namespace Flarial.Runtime.Core;

partial class FlarialClient
{
    public abstract class Private : FlarialClient
    {
        private protected override async Task<bool> VerifyAsync()
        {
            /*
                - Inspect the client's commit hash via an exported symbol.
                - Somewhat "efficient" over an actual hash when updating.
            */

            var hash = $"_{await GetRemoteHashAsync()}_"; unsafe
            {
                fixed (byte* ptr = Encoding.UTF8.GetBytes(hash))
                {
                    var path = Path.GetFullPath(FileName);

                    if (DONT_RESOLVE_DLL_REFERENCES.Open(path) is not { } module)
                        return false;

                    using (module)
                        return !GetProcAddress(module, new(ptr)).IsNull;
                }
            }
        }

        private protected override async Task<bool> OnDownloadAsync<T>(T progress)
        {
            var token = await AccountManager.GetAccessTokenAsync();

            // Custom mirrors may be plain GET endpoints, while the API channels
            // require a token POST. Try POST first, then fall back on 405.
            if (OverrideDownloadUri is not null)
            {
                using var custom = new HttpRequestMessage(HttpMethod.Post, EffectiveDownloadUri);
                custom.Headers.Authorization = new("Bearer", token);

                using var customResponse = await HttpService.SendAsync(custom);
                if (customResponse.StatusCode is HttpStatusCode.MethodNotAllowed)
                {
                    using var fallback = new HttpRequestMessage(HttpMethod.Get, EffectiveDownloadUri);
                    fallback.Headers.Authorization = new("Bearer", token);

                    using var fallbackResponse = await HttpService.SendAsync(fallback);
                    if (!fallbackResponse.IsSuccessStatusCode) return false;

                    await fallbackResponse.DownloadAsync(FileName, progress);
                    return true;
                }

                if (!customResponse.IsSuccessStatusCode) return false;

                await customResponse.DownloadAsync(FileName, progress);
                return true;
            }

            using HttpRequestMessage request = new(HttpMethod.Post, DownloadUri);
            request.Headers.Authorization = new("Bearer", token);

            using var response = await HttpService.SendAsync(request);
            if (!response.IsSuccessStatusCode) return false;

            await response.DownloadAsync(FileName, progress);
            return true;
        }
    }
}