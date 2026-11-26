namespace Wotal.UI.Shared;

/// <summary>
/// The displayed text is separate from the real key saved in the domain model.
/// This object is NEVER used as the MudAutocomplete value; only TValue is.
/// </summary>
public sealed record WotalSearchOption<TValue>(TValue Value, string Text, string? SearchTerms = null);
