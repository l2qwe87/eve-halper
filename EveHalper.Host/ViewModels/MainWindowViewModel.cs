using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using EveHalper.Host.Models;
using EveHalper.Host.Services;

namespace EveHalper.Host.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly AppServices _services;

    private bool _isRunning;
    private CancellationTokenSource? _runCancellation;
    private string _statusText = "Нажмите кнопку, чтобы найти запущенные клиенты.";
    private string _scenarioStatusText = string.Empty;
    private string _scenarioName = string.Empty;
    private string _scenarioKeys = string.Empty;
    private Scenario? _editingScenario;
    private CharacterItem? _selectedCharacter;
    private Scenario? _selectedScenario;

    public MainWindowViewModel(AppServices services)
    {
        _services = services;
        LoadScenarios();
    }

    public ObservableCollection<CharacterItem> Characters { get; } = new();

    public ObservableCollection<Scenario> Scenarios { get; } = new();

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public string ScenarioStatusText
    {
        get => _scenarioStatusText;
        set => SetProperty(ref _scenarioStatusText, value);
    }

    public string ScenarioName
    {
        get => _scenarioName;
        set => SetProperty(ref _scenarioName, value);
    }

    public string ScenarioKeys
    {
        get => _scenarioKeys;
        set => SetProperty(ref _scenarioKeys, value);
    }

    public CharacterItem? SelectedCharacter
    {
        get => _selectedCharacter;
        set
        {
            if (!SetProperty(ref _selectedCharacter, value)) return;

            OnPropertyChanged(nameof(CanMoveUp));
            OnPropertyChanged(nameof(CanMoveDown));
        }
    }

    public Scenario? SelectedScenario
    {
        get => _selectedScenario;
        set => SetProperty(ref _selectedScenario, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (!SetProperty(ref _isRunning, value)) return;

            OnPropertyChanged(nameof(CanRun));
        }
    }

    public bool CanRun => !IsRunning;

    public bool CanMoveUp =>
        SelectedCharacter is not null && Characters.IndexOf(SelectedCharacter) > 0;

    public bool CanMoveDown
    {
        get
        {
            if (SelectedCharacter is null) return false;

            int index = Characters.IndexOf(SelectedCharacter);
            return index >= 0 && index < Characters.Count - 1;
        }
    }

    public string AddScenarioButtonText =>
        _editingScenario is null ? "Добавить сценарий" : "Сохранить изменения";

    public bool IsEditingScenario => _editingScenario is not null;

    public event Action<string>? ScenarioStatusChanged;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void LoadScenarios()
    {
        try
        {
            var stored = _services.Scenarios.Load(out string? warning);
            Scenarios.Clear();

            foreach (Scenario scenario in stored)
                Scenarios.Add(scenario);

            if (!string.IsNullOrEmpty(warning))
                ScenarioStatusText = warning;
            else if (stored.Count > 0)
                ScenarioStatusText = $"Загружено сценариев: {stored.Count}.";
        }
        catch (Exception exception)
        {
            ScenarioStatusText = $"Не удалось загрузить сценарии: {exception.Message}";
        }
    }

    public void RefreshCharacters()
    {
        var windows = _services.EveWindows.FindAllEveWindows().ToList();
        var previousOrder = Characters.Select(c => c.Name).ToList();
        var selectedNames = Characters
            .Where(c => c.IsSelected)
            .Select(c => c.Name)
            .ToHashSet();
        string? selectedName = SelectedCharacter?.Name;

        Characters.Clear();

        foreach (string name in previousOrder)
        {
            EveWindowInfo? window = windows.FirstOrDefault(w => w.CharacterName == name);
            if (window is null)
                continue;

            windows.Remove(window);
            Characters.Add(new CharacterItem(window.CharacterName, window.Handle)
            {
                IsSelected = selectedNames.Contains(name)
            });
        }

        foreach (EveWindowInfo window in windows)
        {
            Characters.Add(new CharacterItem(window.CharacterName, window.Handle)
            {
                IsSelected = selectedNames.Contains(window.CharacterName)
            });
        }

        SelectedCharacter = selectedName is null
            ? null
            : Characters.FirstOrDefault(c => c.Name == selectedName);

        StatusText = Characters.Count == 0
            ? "Окна EVE Online не найдены."
            : $"Найдено персонажей: {Characters.Count}";
    }

    public void MoveSelectedCharacter(int offset)
    {
        if (SelectedCharacter is not { } character)
        {
            StatusText = "Выберите персонажа, чтобы изменить порядок.";
            return;
        }

        int index = Characters.IndexOf(character);
        int target = index + offset;
        if (index < 0 || target < 0 || target >= Characters.Count)
            return;

        Characters.Move(index, target);
        SelectedCharacter = character;
        OnPropertyChanged(nameof(CanMoveUp));
        OnPropertyChanged(nameof(CanMoveDown));

        StatusText = $"«{character.Name}»: позиция {target + 1} из {Characters.Count}.";
    }

    public void SaveScenario()
    {
        string name = (ScenarioName ?? string.Empty).Trim();
        string keysText = (ScenarioKeys ?? string.Empty).Trim();

        if (name.Length == 0)
        {
            ScenarioStatusText = "Укажите название сценария.";
            return;
        }

        if (!KeyCatalog.TryParseSequence(keysText, out var keys, out string? error))
        {
            ScenarioStatusText = error ?? "Некорректная последовательность клавиш.";
            return;
        }

        string normalized = string.Join(" ", keys.Select(k => k.Token));
        var scenario = new Scenario(name, normalized, keys, _editingScenario?.FilePath);

        try
        {
            _services.Scenarios.Save(scenario);
        }
        catch (Exception exception)
        {
            ScenarioStatusText = $"Не удалось сохранить сценарий: {exception.Message}";
            return;
        }

        if (_editingScenario is not null)
        {
            int index = Scenarios.IndexOf(_editingScenario);
            if (index >= 0)
                Scenarios[index] = scenario;
            else
                Scenarios.Add(scenario);

            EndEdit();
            SelectedScenario = scenario;
            ScenarioStatusText = $"Сценарий «{name}» сохранён.";
            return;
        }

        Scenarios.Add(scenario);
        ScenarioName = string.Empty;
        ScenarioKeys = string.Empty;
        ScenarioStatusText = $"Сценарий «{name}» добавлен.";
    }

    public void BeginEditSelectedScenario()
    {
        if (SelectedScenario is not { } scenario)
        {
            ScenarioStatusText = "Выберите сценарий в списке.";
            return;
        }

        _editingScenario = scenario;
        ScenarioName = scenario.Name;
        ScenarioKeys = scenario.KeysText;
        OnPropertyChanged(nameof(AddScenarioButtonText));
        OnPropertyChanged(nameof(IsEditingScenario));
        ScenarioStatusText = $"Редактирование сценария «{scenario.Name}».";
    }

    public void CancelEdit()
    {
        EndEdit();
        ScenarioStatusText = "Редактирование отменено.";
    }

    public void DeleteSelectedScenario()
    {
        if (SelectedScenario is not { } scenario)
        {
            ScenarioStatusText = "Выберите сценарий в списке.";
            return;
        }

        if (ReferenceEquals(scenario, _editingScenario))
            EndEdit();

        try
        {
            _services.Scenarios.Delete(scenario);
        }
        catch (Exception exception)
        {
            ScenarioStatusText = $"Не удалось удалить файл сценария: {exception.Message}";
            return;
        }

        Scenarios.Remove(scenario);
        if (ReferenceEquals(SelectedScenario, scenario))
            SelectedScenario = null;

        ScenarioStatusText = $"Сценарий «{scenario.Name}» удалён.";
    }

    public Task RunSelectedScenarioAsync()
    {
        if (SelectedScenario is not { } scenario)
        {
            ScenarioStatusText = "Выберите сценарий в списке.";
            return Task.CompletedTask;
        }

        return RunScenarioAsync(scenario);
    }

    public async Task RunScenarioAsync(Scenario scenario)
    {
        if (IsRunning)
        {
            ReportRunStatus("Сценарий уже выполняется.");
            return;
        }

        CharacterTarget[] targets = Characters
            .Where(c => c.IsSelected)
            .Select(c => new CharacterTarget(c.Name, c.Handle))
            .ToArray();

        if (targets.Length == 0)
        {
            ReportRunStatus("Отметьте хотя бы одного персонажа.");
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _runCancellation = cancellation;
        IsRunning = true;

        bool completed = false;

        try
        {
            ReportRunStatus($"Сценарий «{scenario.Name}»: подготовка ({targets.Length})...");

            var progress = new Progress<ScenarioProgress>(p =>
            {
                if (completed) return;

                ReportRunStatus(
                    $"«{p.ScenarioName}»: {p.KeyToken} → {p.CharacterName} " +
                    $"({p.CharacterIndex + 1}/{p.CharacterCount})");
            });

            await _services.ScenarioRunner.RunAsync(scenario, targets, progress, cancellation.Token);

            completed = true;
            ReportRunStatus($"Сценарий «{scenario.Name}» выполнен для {targets.Length} персонажей.");
        }
        catch (OperationCanceledException)
        {
            completed = true;
            ReportRunStatus($"Сценарий «{scenario.Name}» остановлен.");
        }
        catch (Exception exception)
        {
            completed = true;
            ReportRunStatus($"Ошибка выполнения сценария: {exception.Message}");
        }
        finally
        {
            completed = true;
            _runCancellation = null;
            IsRunning = false;
        }
    }

    public void StopScenario() => _runCancellation?.Cancel();

    private void EndEdit()
    {
        _editingScenario = null;
        ScenarioName = string.Empty;
        ScenarioKeys = string.Empty;
        OnPropertyChanged(nameof(AddScenarioButtonText));
        OnPropertyChanged(nameof(IsEditingScenario));
    }

    private void ReportRunStatus(string text)
    {
        ScenarioStatusText = text;
        ScenarioStatusChanged?.Invoke(text);
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
