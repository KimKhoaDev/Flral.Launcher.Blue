using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Flarial.Launcher.Controls.PlayerHead;
using Flarial.Launcher.Types;
using Flarial.Launcher.Management;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;

namespace Flarial.Launcher.ViewModels;

public sealed partial class SettingsAppearanceViewModel : ViewModelBase
{
    const int MinOpacityPercent = 50;
    const int MaxOpacityPercent = 100;
    const int OpacityStep = 5;

    readonly AppSettings _settings = ((App)Application.Current!).Settings;

    static Window? MainWindow =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    public bool EffectsEnabled
    {
        get;
        set
        {
            _settings.PerformanceMode = !value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool ShowBackgroundArt
    {
        get;
        set
        {
            _settings.ShowBackgroundArt = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool ShowToasts
    {
        get;
        set
        {
            _settings.ShowToasts = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool PromotionsEnabled
    {
        get;
        set
        {
            _settings.PromotionsEnabled = value;
            _settings.ApplyServerEndpoints();
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool AlwaysOnTop
    {
        get;
        set
        {
            _settings.AlwaysOnTop = value;
            this.RaiseAndSetIfChanged(ref field, value);
            if (MainWindow is { } window) window.Topmost = value;
        }
    }

    public int WindowOpacityPercent
    {
        get;
        set
        {
            var clamped = Math.Clamp(value, MinOpacityPercent, MaxOpacityPercent);
            _settings.WindowOpacity = clamped / 100.0;
            this.RaiseAndSetIfChanged(ref field, clamped);
            this.RaisePropertyChanged(nameof(WindowOpacityText));
            if (MainWindow is { } window) window.Opacity = clamped / 100.0;
        }
    }

    public string WindowOpacityText => $"{WindowOpacityPercent}%";

    public string InterfaceName => _settings.InterfaceStyle switch
    {
        InterfaceStyle.Classic => "Classic",
        InterfaceStyle.Menu => "Menu",
        _ => "Sidebar",
    };

    [Reactive] string _headSkinStatus = string.Empty;

    static readonly FilePickerOpenOptions s_skinPicker = new()
    {
        Title = "Choose a Minecraft skin",
        AllowMultiple = false,
        FileTypeFilter = [new("Skin image (64x64 or 64x32 PNG)") { Patterns = ["*.png"] }]
    };

    public ReactiveCommand<RxVoid, RxVoid> ChooseHeadSkin { get; }
    public ReactiveCommand<RxVoid, RxVoid> ResetHeadSkin { get; }

    public ReactiveCommand<InterfaceStyle, RxVoid> SwitchInterface { get; }

    public ReactiveCommand<RxVoid, RxVoid> IncreaseOpacity { get; }
    public ReactiveCommand<RxVoid, RxVoid> DecreaseOpacity { get; }

    public SettingsAppearanceViewModel()
    {
        // Deferred: the window that raised the click is the one being replaced.
        SwitchInterface = ReactiveCommand.Create<InterfaceStyle>(RequestInterface);
        ChooseHeadSkin = ReactiveCommand.CreateFromTask(OnChooseHeadSkinAsync);
        ResetHeadSkin = ReactiveCommand.Create(OnResetHeadSkin);
        UpdateHeadSkinStatus();

        IncreaseOpacity = ReactiveCommand.Create(() => { WindowOpacityPercent += OpacityStep; });
        DecreaseOpacity = ReactiveCommand.Create(() => { WindowOpacityPercent -= OpacityStep; });

        EffectsEnabled = !_settings.PerformanceMode;
        ShowBackgroundArt = _settings.ShowBackgroundArt;
        ShowToasts = _settings.ShowToasts;
        PromotionsEnabled = _settings.PromotionsEnabled;
        AlwaysOnTop = _settings.AlwaysOnTop;
        WindowOpacityPercent = (int)Math.Round(Math.Clamp(_settings.WindowOpacity, 0.5, 1.0) * 100);
    }

    void UpdateHeadSkinStatus() => HeadSkinStatus = string.IsNullOrWhiteSpace(_settings.HeadSkinPath)
        ? "Using the default head. Pick a skin PNG to show your own."
        : $"Using {Path.GetFileName(_settings.HeadSkinPath)}";

    async Task OnChooseHeadSkinAsync()
    {
        if (MainWindow is not { } window) return;

        var files = await window.StorageProvider.OpenFilePickerAsync(s_skinPicker);
        if (!files.Any()) return;

        var path = files[0].TryGetLocalPath();
        if (path is null || !PlayerHeadSkin.TrySet(path))
        {
            HeadSkinStatus = "That file is not a 64x64 or 64x32 skin PNG.";
            return;
        }

        _settings.HeadSkinPath = path;
        UpdateHeadSkinStatus();
    }

    void OnResetHeadSkin()
    {
        PlayerHeadSkin.TrySet(null);
        _settings.HeadSkinPath = string.Empty;
        UpdateHeadSkinStatus();
    }

    public void RequestInterface(InterfaceStyle style) =>
        Dispatcher.UIThread.Post(() => ((App)Application.Current!).SwitchInterface(style));

    public void Reset()
    {
        EffectsEnabled = true;
        ShowBackgroundArt = true;
        ShowToasts = true;
        PromotionsEnabled = true;
        AlwaysOnTop = false;
        WindowOpacityPercent = MaxOpacityPercent;
        OnResetHeadSkin();
    }
}
