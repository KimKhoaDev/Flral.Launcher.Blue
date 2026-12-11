using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Threading;

namespace Flarial.Launcher.Controls.PlayerHead;

/// <summary>
/// A Minecraft player head drawn as a rotating cube (orthographic projection, six textured faces plus the hat layer).
/// It follows the pointer and sways gently when idle. Right-handed model space: +x right, +y up, +z towards the viewer.
/// </summary>
public sealed class PlayerHead3D : Control
{
    // Angles in radians. Yaw turns the front towards the viewer's right, positive pitch looks down.
    const double MaxYaw = 0.9;
    const double MaxPitch = 0.55;
    const double FollowSeconds = 2.5;

    readonly DispatcherTimer _timer;
    readonly DateTime _started = DateTime.UtcNow;

    Bitmap? _skin;
    double _yaw = -0.45, _pitch = 0.22;
    double _targetYaw = -0.45, _targetPitch = 0.22;
    DateTime _lastPointer = DateTime.MinValue;
    DateTime _lastTick = DateTime.UtcNow;
    bool _animated;
    bool _attached;
    TopLevel? _topLevel;

    public PlayerHead3D()
    {
        IsHitTestVisible = false;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(33), DispatcherPriority.Render, OnTick);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _skin = PlayerHeadSkin.Current;
        PlayerHeadSkin.Changed += OnSkinChanged;

        _animated = !((App)Application.Current!).Settings.PerformanceMode;
        _topLevel = TopLevel.GetTopLevel(this);

        _attached = true;
        if (_animated) _topLevel?.AddHandler(PointerMovedEvent, OnPointerMoved, handledEventsToo: true);

        UpdateTimer();
        InvalidateVisual();
    }

    // The timer only runs while the head can actually be seen, so a hidden menu screen costs nothing.
    void UpdateTimer()
    {
        if (_animated && _attached && IsEffectivelyVisible)
        {
            _lastTick = DateTime.UtcNow;
            _timer.Start();
        }
        else _timer.Stop();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property.Name == nameof(IsEffectivelyVisible)) UpdateTimer();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        _timer.Stop();
        PlayerHeadSkin.Changed -= OnSkinChanged;
        _topLevel?.RemoveHandler(PointerMovedEvent, OnPointerMoved);
        _topLevel = null;

        base.OnDetachedFromVisualTree(e);
    }

    void OnSkinChanged()
    {
        _skin = PlayerHeadSkin.Current;
        InvalidateVisual();
    }

    void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0) return;

        var position = e.GetPosition(this);
        var dx = Math.Clamp((position.X - Bounds.Width / 2) / 320, -1, 1);
        var dy = Math.Clamp((position.Y - Bounds.Height / 2) / 220, -1, 1);

        _targetYaw = dx * MaxYaw;
        _targetPitch = dy * MaxPitch;
        _lastPointer = DateTime.UtcNow;
    }

    void OnTick(object? sender, EventArgs e)
    {
        if (!IsEffectivelyVisible) { _lastTick = DateTime.UtcNow; return; }

        var now = DateTime.UtcNow;
        var dt = Math.Min((now - _lastTick).TotalSeconds, 0.1);
        _lastTick = now;

        if ((now - _lastPointer).TotalSeconds > FollowSeconds)
        {
            var t = (now - _started).TotalSeconds;
            _targetYaw = Math.Sin(t * 0.7) * 0.55 - 0.15;
            _targetPitch = Math.Sin(t * 0.45) * 0.12 + 0.16;
        }

        var blend = 1 - Math.Exp(-dt * 7);
        var yaw = _yaw + (_targetYaw - _yaw) * blend;
        var pitch = _pitch + (_targetPitch - _pitch) * blend;

        // Nothing to redraw once the head has settled.
        if (Math.Abs(yaw - _yaw) < 1e-4 && Math.Abs(pitch - _pitch) < 1e-4) return;

        _yaw = yaw;
        _pitch = pitch;
        InvalidateVisual();
    }

    // One cube face: its top-left, top-right and bottom-left corners (unit cube, half-size 1) and its region in the skin.
    readonly record struct Face(
        (double X, double Y, double Z) TopLeft,
        (double X, double Y, double Z) TopRight,
        (double X, double Y, double Z) BottomLeft,
        int BaseX, int BaseY, int HatX, int HatY);

    static readonly Face[] s_faces =
    [
        // Front (+z)
        new((-1, 1, 1), (1, 1, 1), (-1, -1, 1), PlayerHeadSkin.FrontX, PlayerHeadSkin.FrontY, 40, 8),
        // Back (-z)
        new((1, 1, -1), (-1, 1, -1), (1, -1, -1), PlayerHeadSkin.BackX, PlayerHeadSkin.BackY, 56, 8),
        // The player's right side sits at -x
        new((-1, 1, -1), (-1, 1, 1), (-1, -1, -1), PlayerHeadSkin.RightX, PlayerHeadSkin.RightY, 32, 8),
        // The player's left side sits at +x
        new((1, 1, 1), (1, 1, -1), (1, -1, 1), PlayerHeadSkin.LeftX, PlayerHeadSkin.LeftY, 48, 8),
        // Top (+y), the front edge is its bottom edge
        new((-1, 1, -1), (1, 1, -1), (-1, 1, 1), PlayerHeadSkin.TopX, PlayerHeadSkin.TopY, 40, 0),
        // Bottom (-y)
        new((-1, -1, 1), (1, -1, 1), (-1, -1, -1), PlayerHeadSkin.BottomX, PlayerHeadSkin.BottomY, 48, 0),
    ];

    static readonly IBrush s_shadow = new ImmutableSolidColorBrush(Color.FromArgb(70, 0, 0, 0));
    static readonly IBrush?[] s_shades = new IBrush?[256];

    static IBrush ShadeBrush(byte alpha) => s_shades[alpha] ??= new ImmutableSolidColorBrush(Color.FromArgb(alpha, 0, 0, 0));

    (double X, double Y, double Z) Rotate((double X, double Y, double Z) p)
    {
        var (sy, cy) = Math.SinCos(_yaw);
        var (sp, cp) = Math.SinCos(_pitch);

        var x = p.X * cy + p.Z * sy;
        var z = -p.X * sy + p.Z * cy;

        return (x, p.Y * cp - z * sp, p.Y * sp + z * cp);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var skin = _skin;
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (skin is null || width <= 0 || height <= 0) return;

        var centre = new Point(width / 2, height * 0.46);
        var scale = Math.Min(width, height) * 0.29;

        // Soft ground shadow under the head.
        context.DrawEllipse(s_shadow, null,
            new Point(width / 2, height * 0.9), width * 0.26, height * 0.045);

        DrawLayer(context, skin, centre, scale, 1.0, hat: false);
        DrawLayer(context, skin, centre, scale, 1.12, hat: true);
    }

    void DrawLayer(DrawingContext context, Bitmap skin, Point centre, double scale, double half, bool hat)
    {
        foreach (var face in s_faces)
        {
            var a = Rotate((face.TopLeft.X * half, face.TopLeft.Y * half, face.TopLeft.Z * half));
            var b = Rotate((face.TopRight.X * half, face.TopRight.Y * half, face.TopRight.Z * half));
            var c = Rotate((face.BottomLeft.X * half, face.BottomLeft.Y * half, face.BottomLeft.Z * half));

            // Normal from the two edges; a face is visible when it points towards the viewer (+z).
            var ux = b.X - a.X; var uy = b.Y - a.Y; var uz = b.Z - a.Z;
            var vx = c.X - a.X; var vy = c.Y - a.Y; var vz = c.Z - a.Z;
            var nx = uy * vz - uz * vy;
            var ny = uz * vx - ux * vz;
            var nz = ux * vy - uy * vx;

            // The corner order above (right, then down) makes this cross product point into the face.
            if (nz >= 0) continue;

            var length = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (length < 1e-9) continue;
            nx = -nx / length; ny = -ny / length; nz = -nz / length;

            var p0 = new Point(centre.X + a.X * scale, centre.Y - a.Y * scale);
            var p1 = new Point(centre.X + b.X * scale, centre.Y - b.Y * scale);
            var p3 = new Point(centre.X + c.X * scale, centre.Y - c.Y * scale);

            var matrix = new Matrix(
                (p1.X - p0.X) / 8, (p1.Y - p0.Y) / 8,
                (p3.X - p0.X) / 8, (p3.Y - p0.Y) / 8,
                p0.X, p0.Y);

            var sourceX = hat ? face.HatX : face.BaseX;
            var sourceY = hat ? face.HatY : face.BaseY;

            using (context.PushTransform(matrix))
            {
                context.DrawImage(skin, new Rect(sourceX, sourceY, 8, 8), new Rect(0, 0, 8, 8));

                // Fixed light from the upper left in front; darkens faces turned away from it.
                var light = Math.Max(0, nx * -0.35 + ny * 0.62 + nz * 0.70);
                var shade = (byte)Math.Clamp((1 - (0.50 + 0.50 * light)) * 255, 0, 255);
                if (shade > 0)
                    context.DrawRectangle(ShadeBrush(shade), null, new Rect(0, 0, 8, 8));
            }
        }
    }
}
