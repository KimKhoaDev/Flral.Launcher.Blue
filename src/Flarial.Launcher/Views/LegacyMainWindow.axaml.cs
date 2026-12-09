using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Flarial.Launcher.Management;
using Flarial.Launcher.Types;
using Flarial.Launcher.ViewModels;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace Flarial.Launcher.Views;

// ReSharper disable once PartialTypeWithSinglePart
public sealed partial class LegacyMainWindow : Window
{
    readonly App _application;
    readonly AppSettings _settings;
    readonly List<IDisposable> _subscriptions = [];

    bool _inSettings;

    public LegacyMainWindow()
    {
        InitializeComponent();

        _application = (App)Application.Current!;
        _settings = _application.Settings;

        MainWindow.ToolTipLayerInstance = ToolTipLayer;
        WindowDecorations = WindowDecorations.None;

        _subscriptions.Add(MessageBus.Current.Listen<WindowStateArgs>()
            .Where(static e => e == WindowStateArgs.Minimize)
            .Subscribe(_ => WindowState = WindowState.Minimized));

        _subscriptions.Add(MessageBus.Current.Listen<WindowStateArgs>()
            .Where(static e => e == WindowStateArgs.Close)
            .Subscribe(_ => Close()));

        _subscriptions.Add(MessageBus.Current.Listen<PageTransitions>()
            .Subscribe(PageTransition));

        /*
            - Prevents external apps from messing up the launcher's size and position.
            - For devices with handheld frontends, this prevents the launcher from misbehaving.
        */

        this.GetObservable(WindowStateProperty).Subscribe(_ =>
        {
            if (_ is WindowState.Minimized) return;
            else WindowState = WindowState.Normal;
        });
    }

    protected override void OnClosed(EventArgs e)
    {
        foreach (var subscription in _subscriptions) subscription.Dispose();
        base.OnClosed(e);
    }

    void OnPointerPressed(object? sender, PointerPressedEventArgs args)
    {
        try { BeginMoveDrag(args); }
        catch { }
    }

    // The classic layout has two screens: Home, and Settings (whose tabs animate inside the settings view itself).
    private async void PageTransition(PageTransitions page)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var toHome = page is PageTransitions.HomePage;
        if (toHome != _inSettings) return;

        vm.IsAnimating = true;

        var tasks = new List<Task>();
        Animation? homeViewAnimation;
        Animation? settingsViewAnimation;

        if (toHome)
        {
            if (_settings.PerformanceMode)
            {
                homeViewAnimation = (Animation?)_application.Resources["PerformanceHomePageEnterTransition"];
                settingsViewAnimation = (Animation?)_application.Resources["PerformanceSettingsPageLeaveTransition"];
            }
            else
            {
                homeViewAnimation = (Animation?)_application.Resources["HomePageEnterTransition"];
                settingsViewAnimation = (Animation?)_application.Resources["SettingsPageLeaveTransition"];
            }
        }
        else
        {
            if (_settings.PerformanceMode)
            {
                homeViewAnimation = (Animation?)_application.Resources["PerformanceHomePageLeaveTransition"];
                settingsViewAnimation = (Animation?)_application.Resources["PerformanceSettingsPageEnterTransition"];
            }
            else
            {
                homeViewAnimation = (Animation?)_application.Resources["HomePageLeaveTransition"];
                settingsViewAnimation = (Animation?)_application.Resources["SettingsPageEnterTransition"];
            }
        }

        _inSettings = !toHome;

        if (homeViewAnimation is not null)
            tasks.Add(homeViewAnimation.RunAsync(HomeViewControl));

        if (settingsViewAnimation is not null)
            tasks.Add(settingsViewAnimation.RunAsync(SettingsViewControl));

        await Task.WhenAll(tasks);

        vm.IsAnimating = false;
    }

    void OnLoaded(object? sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        ((MainWindowViewModel)DataContext!).OnLoaded();
    }
}
