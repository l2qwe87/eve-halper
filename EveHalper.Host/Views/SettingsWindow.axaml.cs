using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using EveHalper.Host.Persistence;

namespace EveHalper.Host.Views;

public partial class SettingsWindow : Window
{
    private readonly WindowStateStore _stateStore;
    private readonly Action<double> _mainScaleChanged;
    private readonly Action<double> _overlayScaleChanged;
    private bool _initializing = true;

    public SettingsWindow()
        : this(
            new WindowStateStore(new AppPaths(AppContext.BaseDirectory)),
            static _ => { },
            static _ => { })
    {
    }

    public SettingsWindow(
        WindowStateStore stateStore,
        Action<double> mainScaleChanged,
        Action<double> overlayScaleChanged)
    {
        _stateStore = stateStore;
        _mainScaleChanged = mainScaleChanged;
        _overlayScaleChanged = overlayScaleChanged;

        InitializeComponent();

        MainScaleSlider.Value = stateStore.MainScale;
        OverlayScaleSlider.Value = stateStore.OverlayScale;
        KeyDelayMinBox.Value = stateStore.KeyDelayMin;
        KeyDelayMaxBox.Value = stateStore.KeyDelayMax;
        WindowDelayMinBox.Value = stateStore.WindowDelayMin;
        WindowDelayMaxBox.Value = stateStore.WindowDelayMax;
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

        _stateStore.SetKeyDelayRange(
            GetDelay(KeyDelayMinBox),
            GetDelay(KeyDelayMaxBox));

        SyncDelayBoxes(
            KeyDelayMinBox,
            KeyDelayMaxBox,
            _stateStore.KeyDelayMin,
            _stateStore.KeyDelayMax);
    }

    private void OnWindowDelayChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_initializing || WindowDelayMinBox is null || WindowDelayMaxBox is null)
            return;

        _stateStore.SetWindowDelayRange(
            GetDelay(WindowDelayMinBox),
            GetDelay(WindowDelayMaxBox));

        SyncDelayBoxes(
            WindowDelayMinBox,
            WindowDelayMaxBox,
            _stateStore.WindowDelayMin,
            _stateStore.WindowDelayMax);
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
