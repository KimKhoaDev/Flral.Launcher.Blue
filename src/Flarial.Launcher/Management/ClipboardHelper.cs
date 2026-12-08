using System.Diagnostics;

namespace Flarial.Launcher.Management;

static class ClipboardHelper
{
    internal static bool TryCopy(string text)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("clip.exe")
            {
                RedirectStandardInput = true,
                CreateNoWindow = true
            });

            if (process is null) return false;

            process.StandardInput.Write(text);
            process.StandardInput.Close();
            process.WaitForExit();
            return true;
        }
        catch { return false; }
    }
}
