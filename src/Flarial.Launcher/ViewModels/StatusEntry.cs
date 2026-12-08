using Avalonia.Media;

namespace Flarial.Launcher.ViewModels;

public enum StatusLevel { Ok, Warning, Problem }

public sealed record StatusEntry(string Name, string Detail, StatusLevel Level)
{
    public IBrush Brush => Level switch
    {
        StatusLevel.Ok => Brushes.LimeGreen,
        StatusLevel.Warning => Brushes.Orange,
        _ => Brushes.IndianRed,
    };
}
