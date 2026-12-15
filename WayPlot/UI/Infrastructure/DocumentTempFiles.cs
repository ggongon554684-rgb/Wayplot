namespace WayPlot.UI.Infrastructure;

internal static class DocumentTempFiles
{
    private static string DirectoryPath => Path.Combine(Path.GetTempPath(), "WayPlot", "Documents");

    public static string CreatePath(string extension)
    {
        Directory.CreateDirectory(DirectoryPath);
        return Path.Combine(DirectoryPath, $"{Guid.NewGuid():N}{extension}");
    }

    public static void Cleanup()
    {
        if (!Directory.Exists(DirectoryPath))
            return;

        foreach (var filePath in Directory.EnumerateFiles(DirectoryPath, "*", SearchOption.TopDirectoryOnly))
            File.Delete(filePath);
    }
}
