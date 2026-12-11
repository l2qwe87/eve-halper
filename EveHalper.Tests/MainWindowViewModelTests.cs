using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EveHalper.Host.Persistence;
using EveHalper.Host.Services;
using EveHalper.Host.ViewModels;

namespace EveHalper.Tests;

public sealed class MainWindowViewModelTests
{
    [Fact]
    public void SaveEditAndDeleteScenario_PersistsChanges()
    {
        using var temp = new TempDirectory();
        var viewModel = CreateViewModel(temp);

        viewModel.ScenarioName = "AB";
        viewModel.ScenarioKeys = "f1 alt-f2";
        viewModel.SaveScenario();

        var scenario = Assert.Single(viewModel.Scenarios);
        Assert.Equal("AB", scenario.Name);
        Assert.Equal("F1 Alt-F2", scenario.KeysText);
        Assert.NotNull(scenario.FilePath);
        Assert.True(File.Exists(scenario.FilePath));

        viewModel.SelectedScenario = scenario;
        viewModel.BeginEditSelectedScenario();
        Assert.True(viewModel.IsEditingScenario);
        Assert.Equal("AB", viewModel.ScenarioName);

        viewModel.ScenarioKeys = "Ctrl-F3";
        viewModel.SaveScenario();

        var updated = Assert.Single(viewModel.Scenarios);
        Assert.Equal("Ctrl-F3", updated.KeysText);
        Assert.False(viewModel.IsEditingScenario);
        Assert.Same(updated, viewModel.SelectedScenario);

        viewModel.DeleteSelectedScenario();

        Assert.Empty(viewModel.Scenarios);
        Assert.False(File.Exists(updated.FilePath));
    }

    [Fact]
    public void SaveScenario_ValidatesNameAndKeys()
    {
        using var temp = new TempDirectory();
        var viewModel = CreateViewModel(temp);

        viewModel.ScenarioName = string.Empty;
        viewModel.ScenarioKeys = "F1";
        viewModel.SaveScenario();

        Assert.Contains("название", viewModel.ScenarioStatusText);

        viewModel.ScenarioName = "Bad";
        viewModel.ScenarioKeys = "F9";
        viewModel.SaveScenario();

        Assert.Contains("F9", viewModel.ScenarioStatusText);
        Assert.Empty(viewModel.Scenarios);
    }

    [Fact]
    public void MoveSelectedCharacter_UpdatesOrderAndSelection()
    {
        using var temp = new TempDirectory();
        var viewModel = CreateViewModel(temp);
        var first = new CharacterItem("First", new IntPtr(1));
        var second = new CharacterItem("Second", new IntPtr(2));
        viewModel.Characters.Add(first);
        viewModel.Characters.Add(second);
        viewModel.SelectedCharacter = first;

        Assert.False(viewModel.CanMoveUp);
        Assert.True(viewModel.CanMoveDown);

        viewModel.MoveSelectedCharacter(1);

        Assert.Equal(new[] { "Second", "First" }, viewModel.Characters.Select(c => c.Name));
        Assert.Same(first, viewModel.SelectedCharacter);
        Assert.True(viewModel.CanMoveUp);
        Assert.False(viewModel.CanMoveDown);
    }

    [Fact]
    public async Task RunScenarioAsync_SendsKeysAndReportsCompletion()
    {
        using var temp = new TempDirectory();
        var sender = new RecordingKeySender();
        var services = CreateServices(temp, sender);
        var viewModel = new MainWindowViewModel(services);
        var scenario = TestData.Scenario("Run", "F1 Alt-F2");
        viewModel.Characters.Add(new CharacterItem("Pilot", new IntPtr(42)) { IsSelected = true });

        await viewModel.RunScenarioAsync(scenario);

        Assert.Equal(2, sender.Sent.Count);
        Assert.All(sender.Sent, item => Assert.Equal(new IntPtr(42), item.Handle));
        Assert.False(viewModel.IsRunning);
        Assert.Contains("выполнен", viewModel.ScenarioStatusText);
    }

    [Fact]
    public async Task RunScenarioAsync_RequiresSelectedCharacters()
    {
        using var temp = new TempDirectory();
        var viewModel = CreateViewModel(temp);

        await viewModel.RunScenarioAsync(TestData.Scenario("Run", "F1"));

        Assert.Contains("Отметьте", viewModel.ScenarioStatusText);
        Assert.False(viewModel.IsRunning);
    }

    [Fact]
    public async Task RunScenarioAsync_ReportsSenderErrors()
    {
        using var temp = new TempDirectory();
        var sender = new RecordingKeySender { ExceptionToThrow = new InvalidOperationException("boom") };
        var services = CreateServices(temp, sender);
        var viewModel = new MainWindowViewModel(services);
        viewModel.Characters.Add(new CharacterItem("Pilot", new IntPtr(42)) { IsSelected = true });

        await viewModel.RunScenarioAsync(TestData.Scenario("Run", "F1"));

        Assert.Contains("Ошибка выполнения", viewModel.ScenarioStatusText);
        Assert.Contains("boom", viewModel.ScenarioStatusText);
        Assert.False(viewModel.IsRunning);
    }

    private static MainWindowViewModel CreateViewModel(TempDirectory temp) =>
        new(CreateServices(temp, new RecordingKeySender()));

    private static AppServices CreateServices(TempDirectory temp, RecordingKeySender sender)
    {
        var services = new AppServices(temp.Paths, sender);
        services.WindowState.SetKeyDelayRange(0, 0);
        services.WindowState.SetWindowDelayRange(0, 0);
        return services;
    }
}
