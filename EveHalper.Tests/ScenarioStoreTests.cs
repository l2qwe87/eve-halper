using System.IO;
using EveHalper.Host.Models;
using EveHalper.Host.Persistence;
using EveHalper.Host.Services;

namespace EveHalper.Tests;

public sealed class ScenarioStoreTests
{
    [Fact]
    public void Load_ReadsCamelCaseAndPascalCaseFiles()
    {
        using var temp = new TempDirectory();
        Directory.CreateDirectory(temp.Paths.ScenariosDirectory);
        File.WriteAllText(
            Path.Combine(temp.Paths.ScenariosDirectory, "camel.json"),
            """{"name":"Camel","keys":"F1 F2"}""");
        File.WriteAllText(
            Path.Combine(temp.Paths.ScenariosDirectory, "pascal.json"),
            """{"Name":"Pascal","Keys":"Alt-F1"}""");

        var scenarios = new ScenarioStore(temp.Paths).Load(out string? warning);

        Assert.Null(warning);
        Assert.Equal(2, scenarios.Count);
        Assert.Contains(scenarios, s => s.Name == "Camel" && s.KeysText == "F1 F2");
        Assert.Contains(scenarios, s => s.Name == "Pascal" && s.KeysText == "Alt-F1");
        Assert.All(scenarios, s => Assert.NotNull(s.FilePath));
    }

    [Fact]
    public void Load_ReportsSkippedFiles()
    {
        using var temp = new TempDirectory();
        Directory.CreateDirectory(temp.Paths.ScenariosDirectory);
        File.WriteAllText(Path.Combine(temp.Paths.ScenariosDirectory, "valid.json"), """{"name":"Valid","keys":"F1"}""");
        File.WriteAllText(Path.Combine(temp.Paths.ScenariosDirectory, "invalid-json.json"), "{ nope");
        File.WriteAllText(Path.Combine(temp.Paths.ScenariosDirectory, "invalid-keys.json"), """{"name":"Bad","keys":"F9"}""");

        var scenarios = new ScenarioStore(temp.Paths).Load(out string? warning);

        Assert.Single(scenarios);
        Assert.NotNull(warning);
        Assert.Contains("2", warning);
    }

    [Fact]
    public void SaveAndDelete_RoundTripsScenario()
    {
        using var temp = new TempDirectory();
        var store = new ScenarioStore(temp.Paths);
        var scenario = new Scenario("Round Trip", "F1 Alt-F2", TestData.Parse("F1 Alt-F2"));

        store.Save(scenario);

        Assert.NotNull(scenario.FilePath);
        Assert.True(File.Exists(scenario.FilePath));

        var loaded = store.Load(out string? warning);
        Assert.Null(warning);
        Assert.Single(loaded);
        Assert.Equal("Round Trip", loaded[0].Name);
        Assert.Equal("F1 Alt-F2", loaded[0].KeysText);

        store.Delete(scenario);
        Assert.False(File.Exists(scenario.FilePath));
        Assert.Empty(store.Load(out _));
    }

    [Fact]
    public void Load_ReturnsEmptyWhenDirectoryMissing()
    {
        using var temp = new TempDirectory();

        var scenarios = new ScenarioStore(temp.Paths).Load(out string? warning);

        Assert.Empty(scenarios);
        Assert.Null(warning);
    }

    [Fact]
    public void Save_GeneratesUniqueFileNames()
    {
        using var temp = new TempDirectory();
        var store = new ScenarioStore(temp.Paths);
        var first = new Scenario("Same", "F1", TestData.Parse("F1"));
        var second = new Scenario("Same", "F2", TestData.Parse("F2"));

        store.Save(first);
        store.Save(second);

        Assert.NotNull(first.FilePath);
        Assert.NotNull(second.FilePath);
        Assert.NotEqual(first.FilePath, second.FilePath);
        Assert.Equal(2, store.Load(out _).Count);
    }
}
