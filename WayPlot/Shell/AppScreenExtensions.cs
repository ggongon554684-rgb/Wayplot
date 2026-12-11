namespace WayPlot.Shell;

/// <summary>
/// The single start-up hook for screen contributions. Tier A registers nothing here; later runs
/// add Tier B registrations without editing the hosting Tier A screens.
/// </summary>
public static class AppScreenExtensions
{
    public static void RegisterExtensions()
    {
        // Intentionally empty for Tier A. No placeholder content is registered.
    }
}
