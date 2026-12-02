namespace EveHalper.Host;

public static class AppSettingsStore
{
    public const double MinScale = WindowStateStore.MinScale;
    public const double MaxScale = WindowStateStore.MaxScale;

    public static double MainScale => WindowStateStore.MainScale;

    public static double OverlayScale => WindowStateStore.OverlayScale;

    public static int KeyDelayMin => WindowStateStore.KeyDelayMin;

    public static int KeyDelayMax => WindowStateStore.KeyDelayMax;

    public static int WindowDelayMin => WindowStateStore.WindowDelayMin;

    public static int WindowDelayMax => WindowStateStore.WindowDelayMax;

    public static void SetMainScale(double value) => WindowStateStore.SetMainScale(value);

    public static void SetOverlayScale(double value) => WindowStateStore.SetOverlayScale(value);

    public static void SetKeyDelayRange(int min, int max) => WindowStateStore.SetKeyDelayRange(min, max);

    public static void SetWindowDelayRange(int min, int max) => WindowStateStore.SetWindowDelayRange(min, max);
}
