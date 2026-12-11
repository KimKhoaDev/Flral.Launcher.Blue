using System;
using System.Collections.Generic;
using Avalonia.Collections;
using ReactiveUI;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;

namespace Flarial.Launcher.ViewModels;

public sealed partial class SettingsVersionsViewModel : ViewModelBase
{
    [Reactive]
    bool _isInstalling;

    [Reactive]
    AvaloniaList<VersionItemViewModel> _versions = [];

    /// <summary>The rows actually shown. The list is virtualised, so changing it only realises what is on screen.</summary>
    public AvaloniaList<VersionItemViewModel> FilteredVersions { get; } = [];

    [Reactive]
    string _searchText = string.Empty;

    [Reactive]
    string _summary = "Loading versions...";

    [Reactive]
    bool _hasNoResults;

    public SettingsVersionsViewModel()
    {
        Versions.CollectionChanged += (_, _) => ApplyFilter();
        this.WhenAnyValue(static _ => _.SearchText).Subscribe(_ => ApplyFilter());
    }

    public void RefreshFilter() => ApplyFilter();

    void ApplyFilter()
    {
        var query = SearchText?.Trim() ?? string.Empty;
        var total = Versions.Count;

        List<VersionItemViewModel> matches = new(total);
        foreach (var item in Versions)
            if (query.Length is 0 || item.Version.Contains(query, StringComparison.OrdinalIgnoreCase))
                matches.Add(item);

        // Skip the rebuild when nothing changed (for example repeated notifications while typing).
        var unchanged = matches.Count == FilteredVersions.Count;
        for (var index = 0; unchanged && index < matches.Count; index++)
            unchanged = ReferenceEquals(matches[index], FilteredVersions[index]);

        if (!unchanged)
        {
            FilteredVersions.Clear();
            FilteredVersions.AddRange(matches);
        }

        HasNoResults = total > 0 && matches.Count is 0;
        Summary = total is 0 ? "Loading versions..." : $"{matches.Count} of {total} versions";
    }
}
