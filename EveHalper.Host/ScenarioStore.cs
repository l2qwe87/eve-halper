using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace EveHalper.Host;

public static class ScenarioStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string DirectoryPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Scenarios");

    public static IReadOnlyList<Scenario> Load(out string? warning)
    {
        var scenarios = new List<Scenario>();
        warning = null;

        if (!Directory.Exists(DirectoryPath))
            return scenarios;

        int skipped = 0;

        foreach (string file in Directory.EnumerateFiles(DirectoryPath, "*.json"))
        {
            try
            {
                string json = File.ReadAllText(file);
                ScenarioFile? data = JsonSerializer.Deserialize<ScenarioFile>(json, JsonOptions);

                if (data is null ||
                    string.IsNullOrWhiteSpace(data.Name) ||
                    !KeyCatalog.TryParseSequence(data.Keys ?? string.Empty, out var keys, out _))
                {
                    skipped++;
                    continue;
                }

                string keysText = string.Join(" ", keys.Select(k => k.Token));
                scenarios.Add(new Scenario(data.Name.Trim(), keysText, keys, file));
            }
            catch
            {
                skipped++;
            }
        }

        if (skipped > 0)
            warning = $"Пропущено файлов сценариев с ошибками: {skipped}.";

        return scenarios;
    }

    public static void Save(Scenario scenario)
    {
        Directory.CreateDirectory(DirectoryPath);

        scenario.FilePath ??= CreateFilePath(scenario.Name);

        var data = new ScenarioFile
        {
            Name = scenario.Name,
            Keys = scenario.KeysText
        };

        string json = JsonSerializer.Serialize(data, JsonOptions);
        File.WriteAllText(scenario.FilePath, json);
    }

    public static void Delete(Scenario scenario)
    {
        if (!string.IsNullOrWhiteSpace(scenario.FilePath) && File.Exists(scenario.FilePath))
            File.Delete(scenario.FilePath);
    }

    private static string CreateFilePath(string name)
    {
        string baseName = SanitizeFileName(name);
        string path = Path.Combine(DirectoryPath, baseName + ".json");

        int counter = 2;
        while (File.Exists(path))
        {
            path = Path.Combine(DirectoryPath, $"{baseName} ({counter++}).json");
        }

        return path;
    }

    private static string SanitizeFileName(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string result = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();

        if (result.Length == 0)
            result = "scenario";

        return result;
    }

    private sealed class ScenarioFile
    {
        public string? Name { get; set; }

        public string? Keys { get; set; }
    }
}
