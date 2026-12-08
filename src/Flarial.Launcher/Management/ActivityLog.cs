using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Flarial.Launcher.Management;

static class ActivityLog
{
    const int Capacity = 200;

    static readonly Lock s_lock = new();
    static readonly Queue<string> s_entries = new();

    internal static void Add(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        var line = $"[{DateTime.Now:HH:mm:ss}] {message.Trim()}";
        lock (s_lock)
        {
            s_entries.Enqueue(line);
            while (s_entries.Count > Capacity) s_entries.Dequeue();
        }
    }

    /// <summary>Newest entry first.</summary>
    internal static string[] Recent(int count)
    {
        lock (s_lock)
        {
            var all = s_entries.ToArray();
            var take = Math.Clamp(count, 0, all.Length);
            var result = new string[take];
            for (var index = 0; index < take; index++)
                result[index] = all[all.Length - 1 - index];
            return result;
        }
    }

    internal static string Dump()
    {
        lock (s_lock)
        {
            StringBuilder builder = new();
            foreach (var line in s_entries) builder.AppendLine(line);
            return builder.ToString();
        }
    }
}
