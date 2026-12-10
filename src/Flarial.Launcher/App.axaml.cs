using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Flarial.Launcher.Management;
using Flarial.Launcher.Types;
using Flarial.Launcher.ViewModels;
using Flarial.Launcher.Views;

namespace Flarial.Launcher;

public sealed partial class App : Application
{
    public AppSettings Settings { get; } = AppSettings.Get();

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Settings.ApplyServerEndpoints();
        var lifetime = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;

        lifetime.Exit += (_, _) => Settings.Set();
        lifetime.MainWindow = CreateWindow(new MainWindowViewModel(), Settings.InterfaceStyle);

        base.OnFrameworkInitializationCompleted();
    }

    Window CreateWindow(MainWindowViewModel viewModel, InterfaceStyle style)
    {
        Window window = style switch
        {
            InterfaceStyle.Classic => new LegacyMainWindow(),
            InterfaceStyle.Menu => new MenuWindow(),
            _ => new MainWindow(),
        };

        window.DataContext = viewModel;
        window.Topmost = Settings.AlwaysOnTop;
        window.Opacity = Math.Clamp(Settings.WindowOpacity, 0.5, 1.0);
        return window;
    }

    /// <summary>Swaps the window for another interface style. All styles share the same view-models, so nothing restarts.</summary>
    public async void SwitchInterface(InterfaceStyle style)
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { DataContext: MainWindowViewModel viewModel } previous } lifetime) return;
        if (Settings.InterfaceStyle == style) return;

        Settings.InterfaceStyle = style;

        var window = CreateWindow(viewModel, style);
        window.WindowStartupLocation = WindowStartupLocation.Manual;

        try
        {
            // Keep the new window centred on the same spot as the old one.
            var dx = (int)((previous.Width - window.Width) / 2 * previous.RenderScaling);
            var dy = (int)((previous.Height - window.Height) / 2 * previous.RenderScaling);
            window.Position = new PixelPoint(previous.Position.X + dx, previous.Position.Y + dy);
        }
        catch { window.WindowStartupLocation = WindowStartupLocation.CenterScreen; }

        var finalOpacity = window.Opacity;
        var animated = UiTransitions.Enabled;
        if (animated) window.Opacity = 0;

        // Reassign first so closing the previous window is not treated as closing the main window.
        lifetime.MainWindow = window;
        window.Show();

        if (animated)
        {
            // Crossfade: the new window rises while the old one fades out underneath it.
            await Task.WhenAll(
                UiTransitions.FadeWindowAsync(window, 0, finalOpacity, 240, new CubicEaseOut()),
                UiTransitions.FadeWindowAsync(previous, previous.Opacity, 0, 170, new CubicEaseIn()));
        }

        previous.Close();
    }
}
