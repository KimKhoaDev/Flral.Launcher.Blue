using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Flarial.Launcher.Types;
using Flarial.Launcher.ViewModels;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace Flarial.Launcher.Views;

// ReSharper disable once PartialTypeWithSinglePart
public sealed partial class MenuWindow : Window
{
    readonly List<IDisposable> _subscriptions = [];

    public MenuWindow()
    {
        InitializeComponent();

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

    void OnSettingsClick(object? sender, RoutedEventArgs args) => ShowSection(settings: true);

    void OnExtrasClick(object? sender, RoutedEventArgs args) => ShowSection(settings: false);

    void OnBackClick(object? sender, RoutedEventArgs args)
    {
        SectionScreen.IsVisible = false;
        MainScreen.IsVisible = true;
    }

    void OnTabClick(object? sender, RoutedEventArgs args)
    {
        if (sender is Control { Tag: string page }) ShowPage(page);
    }

    void ShowSection(bool settings)
    {
        MainScreen.IsVisible = false;
        SectionScreen.IsVisible = true;

        SectionTitle.Text = settings ? "Settings" : "Extras";
        SettingsTabs.IsVisible = settings;
        ExtrasTabs.IsVisible = !settings;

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

    void ShowPage(string page)
    {
        PageGeneral.IsVisible = page is "General";
        PageLaunch.IsVisible = page is "Launch";
        PageAppearance.IsVisible = page is "Appearance";
        PageNetwork.IsVisible = page is "Network";
        PageVersions.IsVisible = page is "Versions";
        PageTools.IsVisible = page is "Tools";

        if (DataContext is not MainWindowViewModel { SettingsViewModel: { } settings }) return;

        if (page is "Versions") settings.SettingsVersionsViewModel.RefreshFilter();
        else if (page is "Tools") settings.SettingsToolsViewModel.RefreshStatus();
    }
}
