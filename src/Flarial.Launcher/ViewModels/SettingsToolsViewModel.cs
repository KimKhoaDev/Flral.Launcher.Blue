using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Flarial.Launcher.Management;
using Flarial.Runtime.Core;
using Flarial.Runtime.Game;
using Flarial.Runtime.Services;
using Flarial.Runtime.Unmanaged;
using Flarial.Runtime.Versions;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace Flarial.Launcher.ViewModels;

public sealed class SettingsToolsViewModel : ViewModelBase
{
    const string RepositoryUrl = "https://github.com/KimKhoaDev/Flral.Launcher.Blue";
    const string UpstreamUrl = "https://github.com/flarialmc/Flarial.Launcher";

    static readonly string[] s_clientFiles = ["Flarial.Client.Release.dll", "Flarial.Client.Beta.dll", "Flarial.Client.Alpha.dll"];

    readonly MainWindowViewModel _mainWindowViewModel;
    readonly AppSettings _settings = ((App)Application.Current!).Settings;

    public ObservableCollection<StatusEntry> Status { get; } = [];

    public string AboutVersion => $"Flarial Launcher v{FlarialLauncher.Version}";
    public string AboutRuntime => $".NET {Environment.Version} on {Environment.OSVersion}";

    public ReactiveCommand<RxVoid, RxVoid> RefreshStatusCommand { get; }
    public ReactiveCommand<RxVoid, RxVoid> CheckUpdates { get; }
    public ReactiveCommand<RxVoid, RxVoid> ClearCache { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenConfigFile { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyDiagnostics { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyActivityLog { get; }
    public ReactiveCommand<RxVoid, RxVoid> LaunchVanilla { get; }
    public ReactiveCommand<RxVoid, RxVoid> ResetAll { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenRepository { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenUpstream { get; }

    public SettingsToolsViewModel(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;

        RefreshStatusCommand = ReactiveCommand.Create(RefreshStatus);
        CheckUpdates = ReactiveCommand.CreateFromTask(OnCheckUpdatesAsync);
        ClearCache = ReactiveCommand.Create(OnClearCache);
        OpenConfigFile = ReactiveCommand.Create(OnOpenConfigFile);
        CopyDiagnostics = ReactiveCommand.Create(OnCopyDiagnostics);
        CopyActivityLog = ReactiveCommand.Create(OnCopyActivityLog);
        LaunchVanilla = ReactiveCommand.Create(OnLaunchVanilla);
        ResetAll = ReactiveCommand.CreateFromTask(OnResetAllAsync);
        OpenRepository = ReactiveCommand.Create(static () => NativeMethods.ShellExecute(RepositoryUrl));
        OpenUpstream = ReactiveCommand.Create(static () => NativeMethods.ShellExecute(UpstreamUrl));
    }

    /// <summary>Rebuilds the system checklist. Each probe is isolated so one failure cannot hide the others.</summary>
    public void RefreshStatus() => _ = RefreshStatusAsync();

    async Task RefreshStatusAsync()
    {
        // Process and package probes can take a moment, so they run off the UI thread.
        var registry = _mainWindowViewModel.VersionRegistry;
        var entries = await Task.Run(() => BuildStatus(registry));

        Status.Clear();
        foreach (var entry in entries) Status.Add(entry);
    }

    List<StatusEntry> BuildStatus(VersionRegistry? registry)
    {
        List<StatusEntry> entries = [];

        var gamingServices = Probe(static () => GamingServices.IsInstalled);
        entries.Add(gamingServices switch
        {
            true => new StatusEntry("Gaming Services", "Installed", StatusLevel.Ok),
            false => new StatusEntry("Gaming Services", "Missing. Required to launch.", StatusLevel.Problem),
            _ => new StatusEntry("Gaming Services", "Could not be checked", StatusLevel.Warning),
        });

        var installed = Probe(static () => Minecraft.IsInstalled);
        if (installed is true)
        {
            entries.Add(new StatusEntry("Minecraft", Probe(static () => VersionRegistry.InstalledVersion) ?? "Version unknown", StatusLevel.Ok));

            var sideloaded = Probe(static () => Minecraft.IsSideloaded);
            entries.Add(sideloaded switch
            {
                true => new StatusEntry("Package type", "Sideloaded", StatusLevel.Warning),
                false => new StatusEntry("Package type", "Microsoft Store", StatusLevel.Ok),
                _ => new StatusEntry("Package type", "Could not be checked", StatusLevel.Warning),
            });

            var supported = registry is null ? (bool?)null : Probe(() => registry.IsSupported);
            entries.Add(supported switch
            {
                true => new StatusEntry("Version support", "Supported by Flarial", StatusLevel.Ok),
                false => new StatusEntry("Version support", "Unsupported version", StatusLevel.Problem),
                _ => new StatusEntry("Version support", "Waiting for the version list", StatusLevel.Warning),
            });
        }
        else entries.Add(new StatusEntry("Minecraft", installed is false ? "Not installed" : "Could not be checked", installed is false ? StatusLevel.Problem : StatusLevel.Warning));

        var running = Probe(static () => Minecraft.IsRunning);
        entries.Add(running switch
        {
            true => new StatusEntry("Game process", "Running", StatusLevel.Ok),
            false => new StatusEntry("Game process", "Not running", StatusLevel.Warning),
            _ => new StatusEntry("Game process", "Could not be checked", StatusLevel.Warning),
        });

        var cached = 0;
        foreach (var file in s_clientFiles)
            if (File.Exists(file)) cached++;

        entries.Add(new StatusEntry("Client downloads", cached is 0 ? "Nothing cached yet" : $"{cached} cached DLL(s)", cached is 0 ? StatusLevel.Warning : StatusLevel.Ok));

        return entries;
    }

    static T? Probe<T>(Func<T> probe) where T : struct
    {
        try { return probe(); }
        catch { return null; }
    }

    static string? Probe(Func<string> probe)
    {
        try { return probe(); }
        catch { return null; }
    }

    async Task OnCheckUpdatesAsync()
    {
        _mainWindowViewModel.Toast("Checking for updates...");
        try
        {
            var hasUpdate = await FlarialLauncher.CheckForUpdatesAsync();
            _mainWindowViewModel.Toast(hasUpdate ? "Launcher update available. Restart to install it." : "Launcher is up to date");
        }
        catch { _mainWindowViewModel.Toast("Update check failed"); }
    }

    void OnClearCache()
    {
        var deleted = 0;
        foreach (var file in s_clientFiles)
        {
            try
            {
                if (!File.Exists(file)) continue;
                File.Delete(file);
                deleted++;
            }
            catch { }
        }

        _mainWindowViewModel.Toast(deleted > 0 ? $"Cleared {deleted} cached DLL(s)" : "No cached DLLs found");
        RefreshStatus();
    }

    void OnOpenConfigFile()
    {
        try
        {
            _settings.Set();
            Process.Start(new ProcessStartInfo(Path.GetFullPath("Flarial.Launcher.json")) { UseShellExecute = true });
        }
        catch { _mainWindowViewModel.Toast("Could not open the config file"); }
    }

    void OnCopyDiagnostics()
    {
        var installedVersion = Probe(static () => VersionRegistry.InstalledVersion) ?? "not installed / unknown";

        var text = $"""
            {AboutVersion}
            Runtime: {AboutRuntime}
            Minecraft: {installedVersion}
            Build: {_settings.BuildType}
            CDN: {ServerEndpoints.CdnBaseUrl}
            API: {ServerEndpoints.ApiBaseUrl}
            Links: {ServerEndpoints.DownloadLinksUrl}
            """;

        _mainWindowViewModel.Toast(ClipboardHelper.TryCopy(text) ? "Diagnostics copied" : "Could not copy to the clipboard");
    }

    void OnCopyActivityLog()
    {
        var log = ActivityLog.Dump();
        _mainWindowViewModel.Toast(
            log.Length is 0 ? "The activity log is empty" :
            ClipboardHelper.TryCopy(log) ? "Activity log copied" : "Could not copy to the clipboard");
    }

    void OnLaunchVanilla()
    {
        try
        {
            Process.Start(new ProcessStartInfo("minecraft://") { UseShellExecute = true });
            _mainWindowViewModel.Toast("Launching vanilla Minecraft");
        }
        catch { _mainWindowViewModel.Toast("Could not launch Minecraft"); }
    }

    async Task OnResetAllAsync()
    {
        var choice = await _mainWindowViewModel.ShowMessageBoxAsync(
            "Reset settings",
            "Reset every launcher setting to its default? Your selected client build and custom DLL path are kept.",
            ["Reset", "Cancel"]);

        if (choice != "Reset") return;

        _mainWindowViewModel.SettingsViewModel.ResetAll();
        _mainWindowViewModel.Toast("All settings were reset");
    }
}
