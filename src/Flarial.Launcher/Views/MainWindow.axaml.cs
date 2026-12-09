using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Flarial.Launcher.Management;
using Flarial.Launcher.Types;
using Flarial.Launcher.ViewModels;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace Flarial.Launcher.Views;

// ReSharper disable once PartialTypeWithSinglePart
public sealed partial class MainWindow : Window
{
    public static Canvas? ToolTipLayerInstance { get; internal set; }

    static readonly Animation s_pageFadeIn = new()
    {
        Duration = TimeSpan.FromMilliseconds(160),
        Easing = new QuadraticEaseOut(),
        FillMode = FillMode.Forward,
        Children =
        {
            new KeyFrame
            {
                Cue = new Cue(0),
                Setters = { new Setter(OpacityProperty, 0.0) }
            },
            new KeyFrame
            {
                Cue = new Cue(1),
                Setters = { new Setter(OpacityProperty, 1.0) }
            }
        }
    };

    readonly AppSettings _settings;
    readonly List<IDisposable> _subscriptions = [];
    readonly (RadioButton Button, PageTransitions Page)[] _navigation;

    public MainWindow()
    {
        InitializeComponent();

        _settings = ((App)Application.Current!).Settings;

        _navigation =
        [
            (NavHome, PageTransitions.HomePage),
            (NavVersions, PageTransitions.VersionsPage),
            (NavGeneral, PageTransitions.GeneralPage),
            (NavLaunch, PageTransitions.LaunchPage),
            (NavAppearance, PageTransitions.AppearancePage),
            (NavNetwork, PageTransitions.NetworkPage),
            (NavTools, PageTransitions.ToolsPage),
        ];

        ToolTipLayerInstance = ToolTipLayer;
        WindowDecorations = WindowDecorations.None;
        //ExtendClientAreaToDecorationsHint = true;
        //ExtendClientAreaChromeHints = ExtendClientAreaChromeHints.NoChrome;
        //ExtendClientAreaTitleBarHeightHint = -1;

        _subscriptions.Add(MessageBus.Current.Listen<WindowStateArgs>()
            .Where(static e => e == WindowStateArgs.Minimize)
            .Subscribe(_ => WindowState = WindowState.Minimized));

        _subscriptions.Add(MessageBus.Current.Listen<WindowStateArgs>()
            .Where(static e => e == WindowStateArgs.Close)
            .Subscribe(_ => Close()));

        // Registered before the view-model's own listener, so the fade starts just before the page content is swapped.
        _subscriptions.Add(MessageBus.Current.Listen<PageTransitions>()
            .Subscribe(OnPageChanged));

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
        // A replaced window must stop reacting to launcher-wide messages.
        foreach (var subscription in _subscriptions) subscription.Dispose();
        base.OnClosed(e);
    }

    void OnPointerPressed(object? sender, PointerPressedEventArgs args)
    {
        if (!args.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        try { BeginMoveDrag(args); }
        catch { }
    }

    void OnPageChanged(PageTransitions page)
    {
        // Keeps the sidebar highlight correct when a page is opened from somewhere other than the sidebar.
        foreach (var (button, target) in _navigation)
            button.IsChecked = target == page;

        if (_settings.PerformanceMode)
        {
            PageHost.Opacity = 1;
            return;
        }

        _ = s_pageFadeIn.RunAsync(PageHost);
    }

    void OnLoaded(object? sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        ((MainWindowViewModel)DataContext!).OnLoaded();
    }
}
