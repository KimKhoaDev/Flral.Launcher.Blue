using System;
using System.Buffers;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace Flarial.Runtime.Services;

static partial class HttpService
{
    internal static async Task DownloadAsync<T>(string uri, string path, T progress) where T : IProgress<int>
    {
        using var response = await GetAsync(uri, default);
        await response.DownloadAsync(path, progress);
    }

    extension(HttpResponseMessage response)
    {
        internal async Task DownloadAsync<T>(string path, T progress) where T : IProgress<int>
        {
            var buffer = ArrayPool<byte>.Shared.Rent(s_length);
            try
            {
                response.EnsureSuccessStatusCode();

                using FileStream destination = new(path, FileMode.Create, FileAccess.Write, FileShare.None, s_length, FileOptions.Asynchronous | FileOptions.SequentialScan);
                using var source = await response.Content.ReadAsStreamAsync();

                int count;
                long totalRead = 0;
                int lastPercent = -1;
                var length = response.Content.Headers.ContentLength ?? 0;

                while ((count = await source.ReadAsync(buffer.AsMemory(0, s_length))) != 0)
                {
                    await destination.WriteAsync(buffer.AsMemory(0, count));

                    if (length <= 0)
                        continue;

                    totalRead += count;
                    var percent = (int)(totalRead * 100 / length);
                    if (percent != lastPercent)
                    {
                        lastPercent = percent;
                        progress.Report(percent);
                    }
                }
            }
            catch { try { File.Delete(path); } catch { } throw; }
            finally { ArrayPool<byte>.Shared.Return(buffer); }
        }
    }
}
