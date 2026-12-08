using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Flarial.Runtime.Services;
using Flarial.Runtime.Unmanaged;

namespace Flarial.Launcher.Views;

public sealed partial class HomeView : UserControl
{
    static readonly Cursor s_cursor = new(StandardCursorType.Hand);

    // The page view is rebuilt on every visit, so loaded banners are kept for the lifetime of the app.
    static List<(Promotion Promotion, byte[] Bytes)>? s_loaded;

    public HomeView()
    {
        InitializeComponent();
    }

    void OnInitialized(object? sender, EventArgs args)
    {
        Initialized -= OnInitialized;

        if (s_loaded is { } cached)
        {
            foreach (var (promotion, bytes) in cached) AddPromotion(promotion, bytes);
            return;
        }

        _ = Task.Run(async () =>
        {
            List<(Promotion Promotion, byte[] Bytes)> loaded = [];

            foreach (var promotion in await PromotionService.GetAsync())
            {
                if (await promotion.GetImageAsync() is not { } bytes) continue;
                loaded.Add((promotion, bytes));
            }

            Dispatcher.Post(() =>
            {
                s_loaded ??= loaded;
                foreach (var (promotion, bytes) in loaded) AddPromotion(promotion, bytes);
            }, DispatcherPriority.Background);
        });
    }

    void AddPromotion(Promotion promotion, byte[] bytes)
    {
        using MemoryStream stream = new(bytes, false);

        Border image = new()
        {
            Tag = promotion,
            Width = 320 * 0.8,
            Height = 50 * 0.8,
            Cursor = s_cursor,
            CornerRadius = new CornerRadius(5),
            Background = new ImageBrush
            {
                Source = new Bitmap(stream),
                Stretch = Stretch.UniformToFill,
            }
        };

        image.PointerPressed += OnPointerPressed;
        RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.HighQuality);

        Promotions.Children.Add(image);
    }

    static void OnPointerPressed(object? sender, PointerPressedEventArgs args)
    {
        if (sender is Control { Tag: Promotion promotion } control)
        {
            control.IsEnabled = false; try
            {
                NativeMethods.ShellExecute(promotion.Uri);
                _ = promotion.OnClickAsync();
            }
            finally { control.IsEnabled = true; }
        }
    }
}
