using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace EveHalper.Host;

public partial class SettingsWindow : Window
{
    private readonly Action<double> _mainScaleChanged;
    private readonly Action<double> _overlayScaleChanged;
    private bool _initializing = true;

    public SettingsWindow()
        : this(AppSettingsStore.MainScale, AppSettingsStore.OverlayScale, static _ => { }, static _ => { })
    {
    }

    public SettingsWindow(
        double mainScale,
        double overlayScale,
        Action<double> mainScaleChanged,
        Action<double> overlayScaleChanged)
    {
        InitializeComponent();
        _mainScaleChanged = mainScaleChanged;
        _overlayScaleChanged = overlayScaleChanged;

        MainScaleSlider.Value = mainScale;
        OverlayScaleSlider.Value = overlayScale;
        KeyDelayMinBox.Value = AppSettingsStore.KeyDelayMin;
        KeyDelayMaxBox.Value = AppSettingsStore.KeyDelayMax;
        WindowDelayMinBox.Value = AppSettingsStore.WindowDelayMin;
        WindowDelayMaxBox.Value = AppSettingsStore.WindowDelayMax;
        UpdateLabels();

        _initializing = false;
    }

    private void OnMainScaleValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (sender is not Slider slider)
            return;

        if (MainScaleText is not null)
            MainScaleText.Text = $"{slider.Value:P0}";

        if (!_initializing)
            _mainScaleChanged(slider.Value);
    }

    private void OnOverlayScaleValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (sender is not Slider slider)
            return;

        if (OverlayScaleText is not null)
            OverlayScaleText.Text = $"{slider.Value:P0}";

        if (!_initializing)
            _overlayScaleChanged(slider.Value);
    }

    private void OnKeyDelayChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_initializing || KeyDelayMinBox is null || KeyDelayMaxBox is null)
            return;

        AppSettingsStore.SetKeyDelayRange(
            GetDelay(KeyDelayMinBox),
            GetDelay(KeyDelayMaxBox));

        SyncDelayBoxes(
            KeyDelayMinBox,
            KeyDelayMaxBox,
            AppSettingsStore.KeyDelayMin,
            AppSettingsStore.KeyDelayMax);
    }

    private void OnWindowDelayChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_initializing || WindowDelayMinBox is null || WindowDelayMaxBox is null)
            return;

        AppSettingsStore.SetWindowDelayRange(
            GetDelay(WindowDelayMinBox),
            GetDelay(WindowDelayMaxBox));

        SyncDelayBoxes(
            WindowDelayMinBox,
            WindowDelayMaxBox,
            AppSettingsStore.WindowDelayMin,
            AppSettingsStore.WindowDelayMax);
    }

    private static int GetDelay(NumericUpDown box) =>
        (int)Math.Round((double)(box.Value ?? 0m));

    private void SyncDelayBoxes(NumericUpDown minBox, NumericUpDown maxBox, int min, int max)
    {
        bool previous = _initializing;
        _initializing = true;

        if (GetDelay(minBox) != min)
            minBox.Value = min;

        if (GetDelay(maxBox) != max)
            maxBox.Value = max;

        _initializing = previous;
    }

    private void UpdateLabels()
    {
        if (MainScaleSlider is not null && MainScaleText is not null)
            MainScaleText.Text = $"{MainScaleSlider.Value:P0}";

        if (OverlayScaleSlider is not null && OverlayScaleText is not null)
            OverlayScaleText.Text = $"{OverlayScaleSlider.Value:P0}";
    }
}
