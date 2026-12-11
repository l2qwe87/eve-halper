using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using EveHalper.Host.Interop;
using EveHalper.Host.Models;
using EveHalper.Host.Persistence;

namespace EveHalper.Host.Views;

public partial class OverlayWindow : Window
{
    private readonly Func<Scenario, Task> _runScenario;
    private readonly DispatcherTimer _foregroundTimer;
    private readonly WindowStateStore _stateStore;
    private readonly bool _hasSavedPlacement;
    private IntPtr _hwnd;
    private IntPtr _lastForeground;
    private double _overlayScale = 1.0;

    public OverlayWindow()
        : this(
            new WindowStateStore(new AppPaths(AppContext.BaseDirectory)),
            new ObservableCollection<Scenario>(),
            static _ => Task.CompletedTask)
    {
    }

    public OverlayWindow(
        WindowStateStore stateStore,
        ObservableCollection<Scenario> scenarios,
        Func<Scenario, Task> runScenario)
    {
        _stateStore = stateStore;
        InitializeComponent();

        _hasSavedPlacement = stateStore.Apply(
            this,
            stateStore.Overlay,
            stateStore.OverlayScale,
            baseWidth: 320,
            baseHeight: 480);

        ApplyScale(stateStore.OverlayScale, resizeWindow: !_hasSavedPlacement);
        _runScenario = runScenario;
        ScenarioButtons.ItemsSource = scenarios;

        _foregroundTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _foregroundTimer.Tick += (_, _) => RememberForeground();
    }

    public void SetStatus(string text) => StatusText.Text = text;

    public double Scale => _overlayScale;

    public void ApplyScale(double scale) => ApplyScale(scale, resizeWindow: true);

    private void ApplyScale(double scale, bool resizeWindow)
    {
        if (resizeWindow && _overlayScale > 0)
        {
            double ratio = scale / _overlayScale;
            if (Math.Abs(ratio - 1.0) > 0.0001)
            {
                Width = Math.Max(80, Width * ratio);
                Height = Math.Max(60, Height * ratio);
            }
        }

        _overlayScale = scale;
        ScaleHost.LayoutTransform = new ScaleTransform(scale, scale);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        if (TryGetPlatformHandle() is { } platformHandle)
        {
            _hwnd = platformHandle.Handle;
            ApplyNoActivate();
        }

        if (!_hasSavedPlacement)
            PositionNearRight();

        RememberForeground();
        _foregroundTimer.Start();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _stateStore.SaveOverlay(this, _overlayScale);
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _foregroundTimer.Stop();
        base.OnClosed(e);
    }

    private void OnScenarioButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Scenario scenario })
            return;

        _ = _runScenario(scenario);
        RestoreForeground();
    }

    private void ApplyNoActivate()
    {
        if (_hwnd == IntPtr.Zero) return;

        IntPtr style = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE);
        long newStyle = style.ToInt64() | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(newStyle));
    }

    private void PositionNearRight()
    {
        if (Screens.Primary is not { } screen) return;

        PixelRect area = screen.WorkingArea;
        double scaling = screen.Scaling;
        double widthDip = Bounds.Width > 0 ? Bounds.Width : Width;
        int width = (int)(widthDip * scaling);
        int x = area.Right - width - (int)(20 * scaling);
        int y = area.Y + (int)(80 * scaling);

        Position = new PixelPoint(x, y);
    }

    private void RememberForeground()
    {
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        if (foreground != IntPtr.Zero && foreground != _hwnd)
            _lastForeground = foreground;
    }

    private void RestoreForeground()
    {
        if (_lastForeground != IntPtr.Zero && _lastForeground != _hwnd)
            NativeMethods.SetForegroundWindow(_lastForeground);
    }
}
