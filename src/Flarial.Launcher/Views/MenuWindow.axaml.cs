using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
public sealed partial class MenuWindow : Window
{
    readonly List<IDisposable> _subscriptions = [];

    bool _busy;

    public MenuWindow()
    {
        InitializeComponent();

        MainScreen.RenderTransform = new TranslateTransform();
        SectionScreen.RenderTransform = new TranslateTransform();
        SectionPages.RenderTransform = new TranslateTransform();

        MainWindow.ToolTipLayerInstance = ToolTipLayer;
        WindowDecorations = WindowDecorations.None;

        _subscriptions.Add(MessageBus.Current.Listen<WindowStateArgs>()
            .Where(static e => e == WindowStateArgs.Minimize)
            .Subscribe(_ => WindowState = WindowState.Minimized));

        _subscriptions.Add(MessageBus.Current.Listen<WindowStateArgs>()
            .Where(static e => e == WindowStateArgs.Close)
            .Subscribe(_ => Close()));

        // Same guard as the other interfaces: keep external apps from resizing or moving the launcher.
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
        if (!args.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        try { BeginMoveDrag(args); }
        catch { }
    }

    void OnLoaded(object? sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        ((MainWindowViewModel)DataContext!).OnLoaded();
    }

    async void OnSettingsClick(object? sender, RoutedEventArgs args) => await ShowSectionAsync(settings: true);

    async void OnExtrasClick(object? sender, RoutedEventArgs args) => await ShowSectionAsync(settings: false);

    async void OnBackClick(object? sender, RoutedEventArgs args)
    {
        if (_busy) return;
        _busy = true;

        try
        {
            // The section slides out to the right while the menu slides back in from the left.
            if (UiTransitions.Enabled)
                await UiTransitions.MoveAsync(SectionScreen, 1, 0, 0, 40, 0, 0, 160, new CubicEaseIn());

            SectionScreen.IsVisible = false;
            MainScreen.IsVisible = true;

            if (UiTransitions.Enabled)
                await UiTransitions.MoveAsync(MainScreen, 0, 1, -40, 0, 0, 0, 260, new CubicEaseOut());
            else
                UiTransitions.Reset(MainScreen);
        }
        finally { _busy = false; }
    }

    void OnTabClick(object? sender, RoutedEventArgs args)
    {
        if (sender is not Control { Tag: string page }) return;

        ShowPage(page);

        if (UiTransitions.Enabled)
            _ = UiTransitions.MoveAsync(SectionPages, 0, 1, 0, 0, 16, 0, 230, new CubicEaseOut());
    }

    async Task ShowSectionAsync(bool settings)
    {
        if (_busy) return;
        _busy = true;

        try
        {
            // The menu slides out to the left while the section arrives from the right.
            if (UiTransitions.Enabled)
                await UiTransitions.MoveAsync(MainScreen, 1, 0, 0, -40, 0, 0, 160, new CubicEaseIn());

            MainScreen.IsVisible = false;
            PrepareSection(settings);
            SectionScreen.IsVisible = true;

            if (UiTransitions.Enabled)
                await UiTransitions.MoveAsync(SectionScreen, 0, 1, 40, 0, 0, 0, 260, new CubicEaseOut());
            else
                UiTransitions.Reset(SectionScreen);
        }
        finally { _busy = false; }
    }

    void PrepareSection(bool settings)
    {
        SectionTitle.Text = settings ? "Settings" : "Extras";
        SettingsTabs.IsVisible = settings;
        ExtrasTabs.IsVisible = !settings;
        UiTransitions.Reset(SectionPages);

        if (settings)
        {
            TabGeneral.IsChecked = true;
            ShowPage("General");
        }
        else
        {
            TabVersions.IsChecked = true;
            ShowPage("Versions");
        }
    }

    static void Ensure(Panel host, Func<Control> create)
    {
        if (host.Children.Count is 0) host.Children.Add(create());
    }

    void ShowPage(string page)
    {
        PageGeneral.IsVisible = page is "General";
        PageLaunch.IsVisible = page is "Launch";
        PageAppearance.IsVisible = page is "Appearance";
        PageNetwork.IsVisible = page is "Network";
        PageVersions.IsVisible = page is "Versions";
        PageTools.IsVisible = page is "Tools";

        if (DataContext is not MainWindowViewModel { SettingsViewModel: { } settings }) return;

        // Pages are built the first time they are shown, then kept.
        switch (page)
        {
            case "General": Ensure(PageGeneral, () => new SettingsGeneralView { DataContext = settings.SettingsGeneralViewModel }); break;
            case "Launch": Ensure(PageLaunch, () => new SettingsLaunchView { DataContext = settings.SettingsLaunchViewModel }); break;
            case "Appearance": Ensure(PageAppearance, () => new SettingsAppearanceView { DataContext = settings.SettingsAppearanceViewModel }); break;
            case "Network": Ensure(PageNetwork, () => new SettingsNetworkView { DataContext = settings.SettingsNetworkViewModel }); break;
            case "Versions": Ensure(PageVersions, () => new SettingsVersionsView { DataContext = settings.SettingsVersionsViewModel }); break;
            case "Tools": Ensure(PageTools, () => new SettingsToolsView { DataContext = settings.SettingsToolsViewModel }); break;
        }

        if (page is "Versions") settings.SettingsVersionsViewModel.RefreshFilter();
        else if (page is "Tools") settings.SettingsToolsViewModel.RefreshStatus();
    }
}
