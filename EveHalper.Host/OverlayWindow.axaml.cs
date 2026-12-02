using System;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace EveHalper.Host;

public partial class OverlayWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_NOACTIVATE = 0x08000000L;
    private const long WS_EX_TOOLWINDOW = 0x00000080L;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    private readonly Func<Scenario, Task> _runScenario;
    private readonly DispatcherTimer _foregroundTimer;
    private readonly bool _hasSavedPlacement;
    private IntPtr _hwnd;
    private IntPtr _lastForeground;
    private double _overlayScale = 1.0;

    public OverlayWindow()
        : this(new ObservableCollection<Scenario>(), static _ => Task.CompletedTask)
    {
    }

    public OverlayWindow(ObservableCollection<Scenario> scenarios, Func<Scenario, Task> runScenario)
    {
        InitializeComponent();
        _hasSavedPlacement = WindowStateStore.Apply(
            this,
            WindowStateStore.Overlay,
            AppSettingsStore.OverlayScale,
            baseWidth: 320,
            baseHeight: 480);
        ApplyScale(AppSettingsStore.OverlayScale, resizeWindow: !_hasSavedPlacement);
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
        WindowStateStore.SaveOverlay(this, _overlayScale);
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

        IntPtr style = GetWindowLongPtr(_hwnd, GWL_EXSTYLE);
        long newStyle = style.ToInt64() | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
        SetWindowLongPtr(_hwnd, GWL_EXSTYLE, new IntPtr(newStyle));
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
        IntPtr foreground = GetForegroundWindow();
        if (foreground != IntPtr.Zero && foreground != _hwnd)
            _lastForeground = foreground;
    }

    private void RestoreForeground()
    {
        if (_lastForeground != IntPtr.Zero && _lastForeground != _hwnd)
            SetForegroundWindow(_lastForeground);
    }
}
