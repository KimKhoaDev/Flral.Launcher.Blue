using System;
using Avalonia;
using Flarial.Launcher.Management;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace Flarial.Launcher.ViewModels;

public sealed class SettingsLaunchViewModel : ViewModelBase
{
    const int MaxDelaySeconds = 15;

    readonly AppSettings _settings = ((App)Application.Current!).Settings;

    public bool AutoCloseOnLaunch
    {
        get;
        set
        {
            _settings.AutoCloseOnLaunch = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool MinimizeOnLaunch
    {
        get;
        set
        {
            _settings.MinimizeOnLaunch = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool SkipBetaConfirmation
    {
        get;
        set
        {
            _settings.SkipBetaConfirmation = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool BypassVersionCheck
    {
        get;
        set
        {
            _settings.BypassVersionCheck = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool AutomaticUpdates
    {
        get;
        set
        {
            _settings.AutomaticUpdates = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool SkipClientUpdates
    {
        get;
        set
        {
            _settings.SkipClientUpdates = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public bool FallbackToRelease
    {
        get;
        set
        {
            _settings.FallbackToRelease = value;
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    public int LaunchDelaySeconds
    {
        get;
        set
        {
            var clamped = Math.Clamp(value, 0, MaxDelaySeconds);
            _settings.LaunchDelaySeconds = clamped;
            this.RaiseAndSetIfChanged(ref field, clamped);
            this.RaisePropertyChanged(nameof(LaunchDelayText));
        }
    }

    public string LaunchDelayText => LaunchDelaySeconds == 0 ? "Off" : $"{LaunchDelaySeconds}s";

    public ReactiveCommand<RxVoid, RxVoid> IncreaseDelay { get; }
    public ReactiveCommand<RxVoid, RxVoid> DecreaseDelay { get; }

    public SettingsLaunchViewModel()
    {
        IncreaseDelay = ReactiveCommand.Create(() => { LaunchDelaySeconds += 1; });
        DecreaseDelay = ReactiveCommand.Create(() => { LaunchDelaySeconds -= 1; });
        Load();
    }

    void Load()
    {
        AutoCloseOnLaunch = _settings.AutoCloseOnLaunch;
        MinimizeOnLaunch = _settings.MinimizeOnLaunch;
        SkipBetaConfirmation = _settings.SkipBetaConfirmation;
        BypassVersionCheck = _settings.BypassVersionCheck;
        AutomaticUpdates = _settings.AutomaticUpdates;
        SkipClientUpdates = _settings.SkipClientUpdates;
        FallbackToRelease = _settings.FallbackToRelease;
        LaunchDelaySeconds = _settings.LaunchDelaySeconds;
    }

    public void Reset()
    {
        AutoCloseOnLaunch = false;
        MinimizeOnLaunch = false;
        SkipBetaConfirmation = false;
        BypassVersionCheck = false;
        AutomaticUpdates = true;
        SkipClientUpdates = false;
        FallbackToRelease = true;
        LaunchDelaySeconds = 0;
    }
}
