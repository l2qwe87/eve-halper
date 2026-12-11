using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using EveHalper.Host.Persistence;
using EveHalper.Host.Services;
using EveHalper.Host.ViewModels;

namespace EveHalper.Host.Views;

public partial class MainWindow : Window
{
    private readonly AppServices _services;
    private readonly MainWindowViewModel _viewModel;
    private OverlayWindow? _overlay;
    private SettingsWindow? _settingsWindow;
    private double _mainScale = 1.0;

    public MainWindow()
        : this(new AppServices(new AppPaths(AppContext.BaseDirectory)))
    {
    }

    public MainWindow(AppServices services)
    {
        _services = services;
        InitializeComponent();

        _viewModel = new MainWindowViewModel(services);
        DataContext = _viewModel;

        bool hasSavedPlacement = services.WindowState.Apply(
            this,
            services.WindowState.Main,
            services.WindowState.MainScale,
            baseWidth: 460,
            baseHeight: 760);

        ApplyMainScale(services.WindowState.MainScale, resizeWindow: !hasSavedPlacement);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _viewModel.StopScenario();

        if (_overlay is not null)
            _services.WindowState.SaveOverlay(_overlay, _overlay.Scale);

        _services.WindowState.SaveMain(this, _mainScale);
        base.OnClosing(e);
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e) =>
        _viewModel.RefreshCharacters();

    private void OnMoveCharacterUpClick(object? sender, RoutedEventArgs e) =>
        _viewModel.MoveSelectedCharacter(-1);

    private void OnMoveCharacterDownClick(object? sender, RoutedEventArgs e) =>
        _viewModel.MoveSelectedCharacter(1);

    private void OnAddScenarioClick(object? sender, RoutedEventArgs e) =>
        _viewModel.SaveScenario();

    private void OnEditScenarioClick(object? sender, RoutedEventArgs e) =>
        _viewModel.BeginEditSelectedScenario();

    private void OnCancelEditClick(object? sender, RoutedEventArgs e) =>
        _viewModel.CancelEdit();

    private void OnDeleteScenarioClick(object? sender, RoutedEventArgs e) =>
        _viewModel.DeleteSelectedScenario();

    private async void OnRunScenarioClick(object? sender, RoutedEventArgs e) =>
        await RunScenarioAsync();

    private async Task RunScenarioAsync()
    {
        try
        {
            await _viewModel.RunSelectedScenarioAsync();
        }
        catch (Exception exception)
        {
            _viewModel.ScenarioStatusText = $"Ошибка выполнения сценария: {exception.Message}";
        }
    }

    private void OnStopScenarioClick(object? sender, RoutedEventArgs e) =>
        _viewModel.StopScenario();

    private void ApplyMainScale(double scale, bool resizeWindow = true)
    {
        if (resizeWindow && _mainScale > 0)
        {
            double ratio = scale / _mainScale;
            if (Math.Abs(ratio - 1.0) > 0.0001)
            {
                Width = Math.Max(120, Width * ratio);
                Height = Math.Max(80, Height * ratio);
            }
        }

        _mainScale = scale;
        ScaleHost.LayoutTransform = new ScaleTransform(scale, scale);
    }

    private void OnOpenSettingsClick(object? sender, RoutedEventArgs e)
    {
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(
            _services.WindowState,
            OnMainScaleChanged,
            OnOverlayScaleChanged);

        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show(this);
    }

    private void OnMainScaleChanged(double scale)
    {
        _services.WindowState.SetMainScale(scale);
        ApplyMainScale(scale);
    }

    private void OnOverlayScaleChanged(double scale)
    {
        _services.WindowState.SetOverlayScale(scale);
        _overlay?.ApplyScale(scale);
    }

    private void OnOpenOverlayClick(object? sender, RoutedEventArgs e)
    {
        if (_overlay is not null)
            return;

        _overlay = new OverlayWindow(
            _services.WindowState,
            _viewModel.Scenarios,
            _viewModel.RunScenarioAsync);

        _viewModel.ScenarioStatusChanged += _overlay.SetStatus;
        _overlay.Closed += OnOverlayClosed;
        _overlay.Show();
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        if (_overlay is not null)
            _viewModel.ScenarioStatusChanged -= _overlay.SetStatus;

        _overlay = null;
    }
}
