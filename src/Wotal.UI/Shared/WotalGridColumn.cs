using Microsoft.AspNetCore.Components;

namespace Wotal.UI.Shared;

/// <summary>A reusable column descriptor for WotalDataGrid.</summary>
public sealed class WotalGridColumn<TItem>
{
    public required string Title { get; init; }
    public required RenderFragment<TItem> Cell { get; init; }
    public Func<TItem, object>? SortBy { get; init; }
}
