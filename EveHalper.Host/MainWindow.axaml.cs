using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace EveHalper.Host;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<CharacterItem> _characters = new();
    private readonly ObservableCollection<Scenario> _scenarios = new();
    private Scenario? _editingScenario;
    private OverlayWindow? _overlay;
    private SettingsWindow? _settingsWindow;
    private bool _isRunning;
    private double _mainScale = 1.0;

    public event Action<string>? ScenarioStatusChanged;

    public MainWindow()
    {
        InitializeComponent();
        bool hasSavedPlacement = WindowStateStore.Apply(
            this,
            WindowStateStore.Main,
            AppSettingsStore.MainScale,
            baseWidth: 460,
            baseHeight: 760);
        ApplyMainScale(AppSettingsStore.MainScale, resizeWindow: !hasSavedPlacement);
        CharactersList.ItemsSource = _characters;
        ScenariosList.ItemsSource = _scenarios;
        LoadScenarios();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (_overlay is not null)
        {
            WindowStateStore.SaveOverlay(_overlay, _overlay.Scale);
        }

        WindowStateStore.SaveMain(this, _mainScale);
        base.OnClosing(e);
    }

    private void LoadScenarios()
    {
        try
        {
            var stored = ScenarioStore.Load(out string? warning);
            foreach (Scenario scenario in stored)
            {
                _scenarios.Add(scenario);
            }

            if (!string.IsNullOrEmpty(warning))
                ScenarioStatusText.Text = warning;
            else if (stored.Count > 0)
                ScenarioStatusText.Text = $"Загружено сценариев: {stored.Count}.";
        }
        catch (Exception ex)
        {
            ScenarioStatusText.Text = $"Не удалось загрузить сценарии: {ex.Message}";
        }
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e)
    {
        var windows = EveHelper.FindAllEveWindows().ToList();
        var previousOrder = _characters.Select(c => c.Name).ToList();
        var selectedNames = _characters
            .Where(c => c.IsSelected)
            .Select(c => c.Name)
            .ToHashSet();

        _characters.Clear();

        foreach (string name in previousOrder)
        {
            EveWindowInfo? window = windows.FirstOrDefault(w => w.CharacterName == name);
            if (window is null)
                continue;

            windows.Remove(window);
            _characters.Add(new CharacterItem(window.CharacterName, window.Handle)
            {
                IsSelected = selectedNames.Contains(name)
            });
        }

        foreach (EveWindowInfo window in windows)
        {
            _characters.Add(new CharacterItem(window.CharacterName, window.Handle)
            {
                IsSelected = selectedNames.Contains(window.CharacterName)
            });
        }

        UpdateCharacterMoveButtons();

        StatusText.Text = _characters.Count == 0
            ? "Окна EVE Online не найдены."
            : $"Найдено персонажей: {_characters.Count}";
    }

    private void OnCharactersSelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        UpdateCharacterMoveButtons();

    private void OnMoveCharacterUpClick(object? sender, RoutedEventArgs e) =>
        MoveSelectedCharacter(-1);

    private void OnMoveCharacterDownClick(object? sender, RoutedEventArgs e) =>
        MoveSelectedCharacter(1);

    private void MoveSelectedCharacter(int offset)
    {
        if (CharactersList.SelectedItem is not CharacterItem character)
        {
            StatusText.Text = "Выберите персонажа, чтобы изменить порядок.";
            return;
        }

        int index = _characters.IndexOf(character);
        int target = index + offset;
        if (index < 0 || target < 0 || target >= _characters.Count)
            return;

        _characters.Move(index, target);
        CharactersList.SelectedItem = character;
        UpdateCharacterMoveButtons();

        StatusText.Text = $"«{character.Name}»: позиция {target + 1} из {_characters.Count}.";
    }

    private void UpdateCharacterMoveButtons()
    {
        int index = CharactersList.SelectedItem is CharacterItem character
            ? _characters.IndexOf(character)
            : -1;

        MoveCharacterUpButton.IsEnabled = index > 0;
        MoveCharacterDownButton.IsEnabled = index >= 0 && index < _characters.Count - 1;
    }

    private void OnAddScenarioClick(object? sender, RoutedEventArgs e)
    {
        string name = ScenarioNameBox.Text?.Trim() ?? string.Empty;
        string keysText = ScenarioKeysBox.Text?.Trim() ?? string.Empty;

        if (name.Length == 0)
        {
            ScenarioStatusText.Text = "Укажите название сценария.";
            return;
        }

        if (!KeyCatalog.TryParseSequence(keysText, out var keys, out string? error))
        {
            ScenarioStatusText.Text = error;
            return;
        }

        string normalized = string.Join(" ", keys.Select(k => k.Token));
        var scenario = new Scenario(name, normalized, keys, _editingScenario?.FilePath);

        try
        {
            ScenarioStore.Save(scenario);
        }
        catch (Exception ex)
        {
            ScenarioStatusText.Text = $"Не удалось сохранить сценарий: {ex.Message}";
            return;
        }

        if (_editingScenario is not null)
        {
            int index = _scenarios.IndexOf(_editingScenario);
            if (index >= 0)
            {
                _scenarios[index] = scenario;
            }

            EndEdit();
            ScenariosList.SelectedItem = scenario;
            ScenarioStatusText.Text = $"Сценарий «{name}» сохранён.";
            return;
        }

        _scenarios.Add(scenario);

        ScenarioNameBox.Text = string.Empty;
        ScenarioKeysBox.Text = string.Empty;
        ScenarioStatusText.Text = $"Сценарий «{name}» добавлен.";
    }

    private void OnEditScenarioClick(object? sender, RoutedEventArgs e)
    {
        if (ScenariosList.SelectedItem is not Scenario scenario)
        {
            ScenarioStatusText.Text = "Выберите сценарий в списке.";
            return;
        }

        _editingScenario = scenario;
        ScenarioNameBox.Text = scenario.Name;
        ScenarioKeysBox.Text = scenario.KeysText;
        AddScenarioButton.Content = "Сохранить изменения";
        CancelEditButton.IsVisible = true;
        ScenarioStatusText.Text = $"Редактирование сценария «{scenario.Name}».";
    }

    private void OnCancelEditClick(object? sender, RoutedEventArgs e)
    {
        EndEdit();
        ScenarioStatusText.Text = "Редактирование отменено.";
    }

    private void OnDeleteScenarioClick(object? sender, RoutedEventArgs e)
    {
        if (ScenariosList.SelectedItem is not Scenario scenario)
        {
            ScenarioStatusText.Text = "Выберите сценарий в списке.";
            return;
        }

        if (ReferenceEquals(scenario, _editingScenario))
        {
            EndEdit();
        }

        try
        {
            ScenarioStore.Delete(scenario);
        }
        catch (Exception ex)
        {
            ScenarioStatusText.Text = $"Не удалось удалить файл сценария: {ex.Message}";
            return;
        }

        _scenarios.Remove(scenario);
        ScenarioStatusText.Text = $"Сценарий «{scenario.Name}» удалён.";
    }

    private void EndEdit()
    {
        _editingScenario = null;
        ScenarioNameBox.Text = string.Empty;
        ScenarioKeysBox.Text = string.Empty;
        AddScenarioButton.Content = "Добавить сценарий";
        CancelEditButton.IsVisible = false;
    }

    private async void OnRunScenarioClick(object? sender, RoutedEventArgs e)
    {
        if (ScenariosList.SelectedItem is not Scenario scenario)
        {
            ScenarioStatusText.Text = "Выберите сценарий в списке.";
            return;
        }

        await RunScenarioAsync(scenario);
    }

    public async Task RunScenarioAsync(Scenario scenario)
    {
        if (_isRunning)
        {
            ReportRunStatus("Сценарий уже выполняется.");
            return;
        }

        CharacterItem[] targets = _characters.Where(c => c.IsSelected).ToArray();
        if (targets.Length == 0)
        {
            ReportRunStatus("Отметьте хотя бы одного персонажа.");
            return;
        }

        _isRunning = true;
        RunButton.IsEnabled = false;

        try
        {
            ReportRunStatus($"Сценарий «{scenario.Name}»: подготовка ({targets.Length})...");

            var progress = new Progress<ScenarioProgress>(p =>
                ReportRunStatus(
                    $"«{p.ScenarioName}»: {p.KeyToken} → {p.CharacterName} " +
                    $"({p.CharacterIndex + 1}/{p.CharacterCount})"));

            await ScenarioExecutor.RunAsync(scenario, targets, progress);

            ReportRunStatus($"Сценарий «{scenario.Name}» выполнен для {targets.Length} персонажей.");
        }
        finally
        {
            _isRunning = false;
            RunButton.IsEnabled = true;
        }
    }

    private void ReportRunStatus(string text)
    {
        ScenarioStatusText.Text = text;
        ScenarioStatusChanged?.Invoke(text);
    }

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
            AppSettingsStore.MainScale,
            AppSettingsStore.OverlayScale,
            OnMainScaleChanged,
            OnOverlayScaleChanged);

        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show(this);
    }

    private void OnMainScaleChanged(double scale)
    {
        AppSettingsStore.SetMainScale(scale);
        ApplyMainScale(scale);
    }

    private void OnOverlayScaleChanged(double scale)
    {
        AppSettingsStore.SetOverlayScale(scale);
        _overlay?.ApplyScale(scale);
    }

    private void OnOpenOverlayClick(object? sender, RoutedEventArgs e)
    {
        if (_overlay is not null)
            return;

        _overlay = new OverlayWindow(_scenarios, RunScenarioAsync);
        ScenarioStatusChanged += _overlay.SetStatus;
        _overlay.Closed += OnOverlayClosed;
        _overlay.Show();
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        if (_overlay is not null)
        {
            ScenarioStatusChanged -= _overlay.SetStatus;
        }

        _overlay = null;
    }
}
