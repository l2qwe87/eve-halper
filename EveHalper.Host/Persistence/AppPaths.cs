using System;
using System.IO;

namespace EveHalper.Host.Persistence;

public sealed class AppPaths
{
    public AppPaths(string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory))
            throw new ArgumentException("Base directory is required.", nameof(baseDirectory));

        BaseDirectory = Path.GetFullPath(baseDirectory);
    }

    public string BaseDirectory { get; }

    public string ScenariosDirectory => Path.Combine(BaseDirectory, "Scenarios");

    public string StateDirectory => Path.Combine(BaseDirectory, "WindowState");

    public string StateFilePath => Path.Combine(StateDirectory, "window-state.json");

    public string LegacySettingsFilePath => Path.Combine(BaseDirectory, "Settings", "settings.json");
}
