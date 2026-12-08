using System;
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

    /// <summary>Hides non-matching rows instead of rebuilding them, so typing stays cheap.</summary>
    void ApplyFilter()
    {
        var query = SearchText?.Trim() ?? string.Empty;
        var total = Versions.Count;
        var visible = 0;

        foreach (var item in Versions)
        {
            var match = query.Length is 0 || item.Version.Contains(query, StringComparison.OrdinalIgnoreCase);
            item.IsVisibleInList = match;
            if (match) visible++;
        }

        HasNoResults = total > 0 && visible is 0;
        Summary = total is 0 ? "Loading versions..." : $"{visible} of {total} versions";
    }
}
