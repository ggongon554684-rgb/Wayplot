namespace WayPlot.UI.Infrastructure;

/// <summary>
/// Minimal contract for a shell-hosted screen. The shell currently creates views from a keyed
/// factory dictionary, docks them and disposes them on switch; it has no activation hook, so
/// this contract only carries Title. Existing screens adopt it as they are restyled.
/// </summary>
public interface IScreenView
{
    string Title { get; }
}
