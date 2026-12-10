using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Flarial.Launcher.Controls.PlayerHead;

/// <summary>
/// Source of the texture used by <see cref="PlayerHead3D"/>. Uses the skin file chosen in the settings,
/// or a generic generated head when none is set. Regions follow the standard 64x64 Minecraft skin layout.
/// </summary>
static class PlayerHeadSkin
{
    static Bitmap? s_current;

    internal static event Action? Changed;

    internal static Bitmap Current => s_current ??= LoadConfigured();

    static Bitmap LoadConfigured()
    {
        var path = ((App)Application.Current!).Settings.HeadSkinPath;
        return !string.IsNullOrWhiteSpace(path) && TryLoad(path, out var skin) ? skin : CreateDefault();
    }

    /// <summary>Accepts 64x64 skins and the legacy 64x32 layout; the head regions sit in the top 16 rows of both.</summary>
    internal static bool TryLoad(string path, out Bitmap skin)
    {
        skin = null!;
        try
        {
            if (!File.Exists(path)) return false;

            var bitmap = new Bitmap(path);
            if (bitmap.PixelSize.Width != 64 || bitmap.PixelSize.Height is not (32 or 64))
            {
                bitmap.Dispose();
                return false;
            }

            skin = bitmap;
            return true;
        }
        catch { return false; }
    }

    /// <returns>False when the file is not a usable skin; the current skin is then left unchanged.</returns>
    internal static bool TrySet(string? path)
    {
        Bitmap next;
        if (string.IsNullOrWhiteSpace(path)) next = CreateDefault();
        else if (!TryLoad(path, out next)) return false;

        s_current = next;
        Dispatcher.UIThread.Post(() => Changed?.Invoke());
        return true;
    }

    // Skin regions: (x, y) of each 8x8 face of the head layer.
    internal const int FrontX = 8, FrontY = 8;
    internal const int BackX = 24, BackY = 8;
    internal const int RightX = 0, RightY = 8;
    internal const int LeftX = 16, LeftY = 8;
    internal const int TopX = 8, TopY = 0;
    internal const int BottomX = 16, BottomY = 0;

    // H hair, S skin, W eye white, B pupil, N nose, M mouth
    static readonly string[] s_front = ["HHHHHHHH", "HHHHHHHH", "HSSSSSSH", "SWBSSBWS", "SSSNNSSS", "SSMMMMSS", "SSSSSSSS", "SSSSSSSS"];
    static readonly string[] s_back = ["HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "SSSSSSSS", "SSSSSSSS"];
    static readonly string[] s_right = ["HHHHHHHH", "HHHHHHHH", "HHHHSSSS", "HHHHSSSS", "HHSSSSSS", "SSSSSSSS", "SSSSSSSS", "SSSSSSSS"];
    static readonly string[] s_left = ["HHHHHHHH", "HHHHHHHH", "SSSSHHHH", "SSSSHHHH", "SSSSSSHH", "SSSSSSSS", "SSSSSSSS", "SSSSSSSS"];
    static readonly string[] s_top = ["HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH", "HHHHHHHH"];
    static readonly string[] s_bottom = ["SSSSSSSS", "SSSSSSSS", "SSSSSSSS", "SSSSSSSS", "SSSSSSSS", "SSSSSSSS", "SSSSSSSS", "SSSSSSSS"];

    static (byte R, byte G, byte B) Color(char code) => code switch
    {
        'H' => (0x4A, 0x33, 0x22),
        'W' => (0xFF, 0xFF, 0xFF),
        'B' => (0x3A, 0x3F, 0x8F),
        'N' => (0xA0, 0x6B, 0x4D),
        'M' => (0x8B, 0x4F, 0x3A),
        _ => (0xC4, 0x9A, 0x7C),
    };

    static Bitmap CreateDefault()
    {
        const int size = 64;
        var pixels = new byte[size * size * 4];

        void Face(string[] rows, int originX, int originY, int seed)
        {
            for (var y = 0; y < 8; y++)
                for (var x = 0; x < 8; x++)
                {
                    var (r, g, b) = Color(rows[y][x]);

                    // Light deterministic grain so flat colours read as pixel art.
                    var hash = (uint)((x + originX) * 73856093 ^ (y + originY) * 19349663 ^ seed * 83492791);
                    var shift = (int)(hash % 13) - 6;

                    var index = ((originY + y) * size + originX + x) * 4;
                    pixels[index + 0] = (byte)Math.Clamp(b + shift, 0, 255);
                    pixels[index + 1] = (byte)Math.Clamp(g + shift, 0, 255);
                    pixels[index + 2] = (byte)Math.Clamp(r + shift, 0, 255);
                    pixels[index + 3] = 255;
                }
        }

        Face(s_front, FrontX, FrontY, 1);
        Face(s_back, BackX, BackY, 2);
        Face(s_right, RightX, RightY, 3);
        Face(s_left, LeftX, LeftY, 4);
        Face(s_top, TopX, TopY, 5);
        Face(s_bottom, BottomX, BottomY, 6);

        var bitmap = new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using var buffer = bitmap.Lock();

        for (var y = 0; y < size; y++)
            Marshal.Copy(pixels, y * size * 4, buffer.Address + y * buffer.RowBytes, size * 4);

        return bitmap;
    }
}
