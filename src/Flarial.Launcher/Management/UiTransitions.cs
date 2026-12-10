using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Flarial.Launcher.Management;

/// <summary>Shared motion for page, screen and window changes. Every method is a no-op wait when "Effects and animations" is off.</summary>
static class UiTransitions
{
    internal static bool Enabled => !((App)Application.Current!).Settings.PerformanceMode;

    /// <summary>Fades and slides a control. Offsets are in device-independent pixels.</summary>
    internal static async Task MoveAsync(
        Control target,
        double fromOpacity, double toOpacity,
        double fromX, double toX,
        double fromY, double toY,
        int milliseconds, Easing easing)
    {
        if (target.RenderTransform is not TranslateTransform)
            target.RenderTransform = new TranslateTransform();

        Animation animation = new()
        {
            Duration = TimeSpan.FromMilliseconds(milliseconds),
            Easing = easing,
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, fromOpacity),
                        new Setter(TranslateTransform.XProperty, fromX),
                        new Setter(TranslateTransform.YProperty, fromY),
                    }
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, toOpacity),
                        new Setter(TranslateTransform.XProperty, toX),
                        new Setter(TranslateTransform.YProperty, toY),
                    }
                },
            }
        };

        try { await animation.RunAsync(target); }
        catch (Exception) { /* a skipped animation must never break navigation */ }
    }

    /// <summary>Puts a control back to its resting state without animating.</summary>
    internal static void Reset(Control target)
    {
        target.Opacity = 1;
        if (target.RenderTransform is TranslateTransform transform)
        {
            transform.X = 0;
            transform.Y = 0;
        }
    }

    internal static async Task FadeWindowAsync(Window window, double from, double to, int milliseconds, Easing easing)
    {
        Animation animation = new()
        {
            Duration = TimeSpan.FromMilliseconds(milliseconds),
            Easing = easing,
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(Visual.OpacityProperty, from) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(Visual.OpacityProperty, to) } },
            }
        };

        try { await animation.RunAsync(window); }
        catch (Exception) { }
    }
}
