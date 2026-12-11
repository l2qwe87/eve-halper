using System;
using System.IO;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using EveHalper.Host.Models;

namespace EveHalper.Host.Persistence;

public sealed class WindowStateStore
{
    public const double MinScale = 0.5;
    public const double MaxScale = 2.0;

    public const int DefaultKeyDelayMin = 150;
    public const int DefaultKeyDelayMax = 450;
    public const int DefaultWindowDelayMin = 250;
    public const int DefaultWindowDelayMax = 750;

    private const double DefaultScale = 0.5;

    private readonly AppPaths _paths;
    private WindowStateData _state;

    public WindowStateStore(AppPaths paths)
    {
        _paths = paths;
        _state = Load();
    }

    public string DirectoryPath => _paths.StateDirectory;

    private string FilePath => _paths.StateFilePath;

    public double MainScale => ClampScale(_state.MainScale);

    public double OverlayScale => ClampScale(_state.OverlayScale);

    public int KeyDelayMin => ClampDelay(_state.KeyDelayMin ?? DefaultKeyDelayMin);

    public int KeyDelayMax => Math.Max(KeyDelayMin, ClampDelay(_state.KeyDelayMax ?? DefaultKeyDelayMax));

    public int WindowDelayMin => ClampDelay(_state.WindowDelayMin ?? DefaultWindowDelayMin);

    public int WindowDelayMax => Math.Max(WindowDelayMin, ClampDelay(_state.WindowDelayMax ?? DefaultWindowDelayMax));

    public WindowPlacement? Main => _state.Main;

    public WindowPlacement? Overlay => _state.Overlay;

    public void SetMainScale(double value)
    {
        _state.MainScale = ClampScale(value);
        Persist();
    }

    public void SetOverlayScale(double value)
    {
        _state.OverlayScale = ClampScale(value);
        Persist();
    }

    public void SetKeyDelayRange(int min, int max)
    {
        _state.KeyDelayMin = ClampDelay(min);
        _state.KeyDelayMax = Math.Max(_state.KeyDelayMin.Value, ClampDelay(max));
        Persist();
    }

    public void SetWindowDelayRange(int min, int max)
    {
        _state.WindowDelayMin = ClampDelay(min);
        _state.WindowDelayMax = Math.Max(_state.WindowDelayMin.Value, ClampDelay(max));
        Persist();
    }

    public bool Apply(
        Window window,
        WindowPlacement? placement,
        double scale,
        double baseWidth,
        double baseHeight)
    {
        if (placement is null || placement.Width <= 0 || placement.Height <= 0)
            return false;

        // В старом формате масштаб не сохранялся. Восстанавливаем его
        // из отношения сохранённого размера к базовому размеру окна.
        double savedScale = placement.Scale;
        if (savedScale <= 0 && baseWidth > 0)
            savedScale = placement.Width / baseWidth;
        if (savedScale <= 0) savedScale = 1.0;

        double layoutWidth = placement.Width / savedScale;
        double layoutHeight = placement.Height / savedScale;

        if (layoutWidth <= 0) layoutWidth = baseWidth;
        if (layoutHeight <= 0) layoutHeight = baseHeight;

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Width = Math.Max(120, layoutWidth * scale);
        window.Height = Math.Max(80, layoutHeight * scale);
        window.Position = new PixelPoint(placement.X, placement.Y);
        return true;
    }

    public void SaveMain(Window window, double scale)
    {
        _state.MainScale = ClampScale(scale);
        _state.Main = Capture(window, scale);
        Persist();
    }

    public void SaveOverlay(Window window, double scale)
    {
        _state.OverlayScale = ClampScale(scale);
        _state.Overlay = Capture(window, scale);
        Persist();
    }

    private static WindowPlacement Capture(Window window, double scale) => new()
    {
        X = window.Position.X,
        Y = window.Position.Y,
        Width = window.Bounds.Width > 0 ? window.Bounds.Width : window.Width,
        Height = window.Bounds.Height > 0 ? window.Bounds.Height : window.Height,
        Scale = scale
    };

    private static double ClampScale(double value) =>
        double.IsFinite(value) && value > 0
            ? Math.Clamp(value, MinScale, MaxScale)
            : DefaultScale;

    private static int ClampDelay(int value) => Math.Max(0, value);

    private WindowStateData Load()
    {
        try
        {
            WindowStateData data;

            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                data = JsonSerializer.Deserialize(json, AppJsonContext.Default.WindowStateData) ?? new WindowStateData();
            }
            else
            {
                data = new WindowStateData();
            }

            if (data.MainScale <= 0 || data.OverlayScale <= 0)
            {
                (double legacyMain, double legacyOverlay) = LoadLegacyScales();

                if (data.MainScale <= 0)
                    data.MainScale = legacyMain > 0 ? legacyMain : DefaultScale;

                if (data.OverlayScale <= 0)
                    data.OverlayScale = legacyOverlay > 0 ? legacyOverlay : DefaultScale;
            }

            return data;
        }
        catch
        {
            return new WindowStateData
            {
                MainScale = DefaultScale,
                OverlayScale = DefaultScale
            };
        }
    }

    private (double Main, double Overlay) LoadLegacyScales()
    {
        try
        {
            string legacyPath = _paths.LegacySettingsFilePath;
            if (!File.Exists(legacyPath))
                return (0, 0);

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(legacyPath));
            JsonElement root = document.RootElement;

            double main = root.TryGetProperty("mainScale", out JsonElement mainElement) &&
                          mainElement.TryGetDouble(out double mainValue)
                ? mainValue
                : 0;

            double overlay = root.TryGetProperty("overlayScale", out JsonElement overlayElement) &&
                             overlayElement.TryGetDouble(out double overlayValue)
                ? overlayValue
                : 0;

            return (main, overlay);
        }
        catch
        {
            return (0, 0);
        }
    }

    private void Persist()
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            string json = JsonSerializer.Serialize(_state, AppJsonContext.Default.WindowStateData);
            File.WriteAllText(FilePath, json);
        }
        catch
        {
            // Не даём ошибке сохранения положения окон уронить приложение.
        }
    }
}
