namespace EveHalper.Host.Models;

public sealed record ScenarioProgress(
    string ScenarioName,
    string CharacterName,
    int CharacterIndex,
    int CharacterCount,
    string KeyToken,
    int KeyIndex,
    int KeyCount);
