using System.Collections.Generic;

namespace EveHalper.Host.Models;

public sealed class Scenario
{
    public Scenario(string name, string keysText, IReadOnlyList<EveKey> keys, string? filePath = null)
    {
        Name = name;
        KeysText = keysText;
        Keys = keys;
        FilePath = filePath;
    }

    public string Name { get; }

    public string KeysText { get; }

    public IReadOnlyList<EveKey> Keys { get; }

    public string? FilePath { get; set; }
}
