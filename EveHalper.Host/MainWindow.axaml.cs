using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace EveHalper.Host;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<CharacterItem> _characters = new();
    private readonly ObservableCollection<Scenario> _scenarios = new();
    private Scenario? _editingScenario;

    public MainWindow()
    {
        InitializeComponent();
        CharactersList.ItemsSource = _characters;
        ScenariosList.ItemsSource = _scenarios;
        LoadScenarios();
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
        _characters.Clear();

        foreach (var window in EveHelper.FindAllEveWindows())
        {
            _characters.Add(new CharacterItem(window.CharacterName, window.Handle));
        }

        StatusText.Text = _characters.Count == 0
            ? "Окна EVE Online не найдены."
            : $"Найдено персонажей: {_characters.Count}";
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

        CharacterItem[] targets = _characters.Where(c => c.IsSelected).ToArray();
        if (targets.Length == 0)
        {
            ScenarioStatusText.Text = "Отметьте хотя бы одного персонажа.";
            return;
        }

        RunButton.IsEnabled = false;
        ScenarioStatusText.Text = $"Отправка «{scenario.Name}» в {targets.Length} окон...";

        try
        {
            await Task.Run(() =>
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    KeySender.SendSequence(targets[i].Handle, scenario.Keys);

                    // Пауза между персонажами: 500-1500 мс.
                    if (i < targets.Length - 1)
                        Thread.Sleep(Random.Shared.Next(500, 1501));
                }
            });

            ScenarioStatusText.Text =
                $"Сценарий «{scenario.Name}» отправлен в {targets.Length} окон.";
        }
        finally
        {
            RunButton.IsEnabled = true;
        }
    }
}
