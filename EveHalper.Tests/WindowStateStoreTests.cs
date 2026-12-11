using System.IO;
using EveHalper.Host.Persistence;

namespace EveHalper.Tests;

public sealed class WindowStateStoreTests
{
    [Fact]
    public void Load_UsesDefaultsWhenFileMissing()
    {
        using var temp = new TempDirectory();

        var store = new WindowStateStore(temp.Paths);

        Assert.Equal(0.5, store.MainScale);
        Assert.Equal(0.5, store.OverlayScale);
        Assert.Equal(WindowStateStore.DefaultKeyDelayMin, store.KeyDelayMin);
        Assert.Equal(WindowStateStore.DefaultKeyDelayMax, store.KeyDelayMax);
        Assert.Equal(WindowStateStore.DefaultWindowDelayMin, store.WindowDelayMin);
        Assert.Equal(WindowStateStore.DefaultWindowDelayMax, store.WindowDelayMax);
        Assert.Null(store.Main);
        Assert.Null(store.Overlay);
    }

    [Fact]
    public void Load_ClampsScalesAndDelays()
    {
        using var temp = new TempDirectory();
        Directory.CreateDirectory(temp.Paths.StateDirectory);
        File.WriteAllText(
            temp.Paths.StateFilePath,
            """
            {
              "mainScale": 5,
              "overlayScale": 0.1,
              "keyDelayMin": -10,
              "keyDelayMax": 100,
              "windowDelayMin": 200,
              "windowDelayMax": 50,
              "main": { "x": 5, "y": 6, "width": 500, "height": 600, "scale": 1 }
            }
            """);

        var store = new WindowStateStore(temp.Paths);

        Assert.Equal(WindowStateStore.MaxScale, store.MainScale);
        Assert.Equal(WindowStateStore.MinScale, store.OverlayScale);
        Assert.Equal(0, store.KeyDelayMin);
        Assert.Equal(100, store.KeyDelayMax);
        Assert.Equal(200, store.WindowDelayMin);
        Assert.Equal(200, store.WindowDelayMax);
        Assert.Equal(5, store.Main!.X);
        Assert.Equal(6, store.Main.Y);
    }

    [Fact]
    public void SetMethods_PersistClampedValues()
    {
        using var temp = new TempDirectory();
        var store = new WindowStateStore(temp.Paths);

        store.SetMainScale(3);
        store.SetOverlayScale(0.1);
        store.SetKeyDelayRange(500, 100);
        store.SetWindowDelayRange(50, 25);

        var reloaded = new WindowStateStore(temp.Paths);
        Assert.Equal(WindowStateStore.MaxScale, reloaded.MainScale);
        Assert.Equal(WindowStateStore.MinScale, reloaded.OverlayScale);
        Assert.Equal(500, reloaded.KeyDelayMin);
        Assert.Equal(500, reloaded.KeyDelayMax);
        Assert.Equal(50, reloaded.WindowDelayMin);
        Assert.Equal(50, reloaded.WindowDelayMax);
    }

    [Fact]
    public void Load_MigratesLegacySettingsScales()
    {
        using var temp = new TempDirectory();
        string legacyDirectory = Path.Combine(temp.Root, "Settings");
        Directory.CreateDirectory(legacyDirectory);
        File.WriteAllText(
            Path.Combine(legacyDirectory, "settings.json"),
            """{"mainScale":1.5,"overlayScale":1.25}""");

        var store = new WindowStateStore(temp.Paths);

        Assert.Equal(1.5, store.MainScale);
        Assert.Equal(1.25, store.OverlayScale);
    }

    [Fact]
    public void Load_UsesDefaultsForBrokenStateFile()
    {
        using var temp = new TempDirectory();
        Directory.CreateDirectory(temp.Paths.StateDirectory);
        File.WriteAllText(temp.Paths.StateFilePath, "{ broken");

        var store = new WindowStateStore(temp.Paths);

        Assert.Equal(0.5, store.MainScale);
        Assert.Equal(0.5, store.OverlayScale);
        Assert.Equal(WindowStateStore.DefaultKeyDelayMin, store.KeyDelayMin);
    }
}
