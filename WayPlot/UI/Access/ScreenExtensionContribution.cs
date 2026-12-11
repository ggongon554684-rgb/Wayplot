namespace WayPlot.UI.Access;

/// <summary>
/// Plain inputs a screen turns into controls. Contributions never carry a DTO, a view model or
/// a database dependency. The hosting screen decides where a contribution is rendered.
/// </summary>
public abstract record ScreenExtensionContribution;

/// <summary>A filter button. The click delegate is supplied by the registering feature.</summary>
public sealed record FilterContribution(
    string Text,
    Action Click,
    ButtonKind Kind = ButtonKind.Secondary) : ScreenExtensionContribution;

/// <summary>An action button.</summary>
public sealed record ActionContribution(
    string Text,
    Action Click,
    ButtonKind Kind = ButtonKind.Secondary) : ScreenExtensionContribution;

/// <summary>
/// A list column. Width is in logical pixels; the lookup receives the existing record id type.
/// </summary>
public sealed record ColumnContribution(
    string Header,
    int Width,
    Func<Guid, string> Lookup) : ScreenExtensionContribution;

/// <summary>A (category, value) pair understood by StatusPill.SetStatus.</summary>
public sealed record BadgeContribution(string Category, string Value) : ScreenExtensionContribution;

/// <summary>A summary tile. The value delegate is evaluated when the host rebuilds the tiles.</summary>
public sealed record TileContribution(string Label, Func<string> Value) : ScreenExtensionContribution;

/// <summary>A button whose click receives the host's selected record id, or Guid.Empty when none is selected.</summary>
public sealed record RecordActionContribution(
    string Text,
    Action<Guid> Click,
    ButtonKind Kind = ButtonKind.Secondary) : ScreenExtensionContribution;

/// <summary>A detail section built from the selected record id.</summary>
public sealed record SectionContribution(Func<Guid, Control> Build) : ScreenExtensionContribution;
