using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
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

    readonly AppSettings _settings;
    readonly List<IDisposable> _subscriptions = [];

    int _pageIndex;
    (PageTransitions Page, Panel Host)[] _hosts = [];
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

        PageHost.RenderTransform = new TranslateTransform();
        _hosts =
        [
            (PageTransitions.HomePage, HostHome),
            (PageTransitions.VersionsPage, HostVersions),
            (PageTransitions.GeneralPage, HostGeneral),
            (PageTransitions.LaunchPage, HostLaunch),
            (PageTransitions.AppearancePage, HostAppearance),
            (PageTransitions.NetworkPage, HostNetwork),
            (PageTransitions.ToolsPage, HostTools),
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

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        // The start page must exist before the first frame; every other page is built when it is first opened.
        EnsurePage(PageTransitions.HomePage);
    }

    // Built once and then kept alive: a page is never torn down while its bindings can still change.
    void EnsurePage(PageTransitions page)
    {
        if (DataContext is not MainWindowViewModel viewModel) return;

        foreach (var (target, host) in _hosts)
        {
            if (target != page || host.Children.Count > 0) continue;

            var settings = viewModel.SettingsViewModel;
            Control view = page switch
            {
                PageTransitions.VersionsPage => new SettingsVersionsView { DataContext = settings.SettingsVersionsViewModel },
                PageTransitions.GeneralPage => new SettingsGeneralView { DataContext = settings.SettingsGeneralViewModel },
                PageTransitions.LaunchPage => new SettingsLaunchView { DataContext = settings.SettingsLaunchViewModel },
                PageTransitions.AppearancePage => new SettingsAppearanceView { DataContext = settings.SettingsAppearanceViewModel },
                PageTransitions.NetworkPage => new SettingsNetworkView { DataContext = settings.SettingsNetworkViewModel },
                PageTransitions.ToolsPage => new SettingsToolsView { DataContext = settings.SettingsToolsViewModel },
                _ => new HomeView { DataContext = viewModel.HomeViewModel },
            };

            host.Children.Add(view);
            return;
        }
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
        EnsurePage(page);

        // Keeps the sidebar highlight correct when a page is opened from somewhere other than the sidebar.
        var index = 0;
        for (var i = 0; i < _navigation.Length; i++)
        {
            var (button, target) = _navigation[i];
            button.IsChecked = target == page;
            if (target == page) index = i;
        }

        // Content enters from the direction of travel: pages lower in the sidebar rise up, higher ones drop in.
        var direction = index >= _pageIndex ? 1 : -1;
        _pageIndex = index;

        if (!UiTransitions.Enabled)
        {
            UiTransitions.Reset(PageHost);
            return;
        }

        _ = UiTransitions.MoveAsync(PageHost, 0, 1, 0, 0, 22 * direction, 0, 280, new CubicEaseOut());
    }

    void OnLoaded(object? sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        ((MainWindowViewModel)DataContext!).OnLoaded();
    }
}
