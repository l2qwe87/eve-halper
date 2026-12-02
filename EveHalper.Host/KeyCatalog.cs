using System;
using System.Collections.Generic;
using System.Linq;

public sealed record EveKey(string Token, ushort VirtualKey, bool Ctrl, bool Alt);

/// <summary>
/// Справочник допустимых клавиш и комбинаций для EVE Online:
/// F1-F8, Alt-F1..Alt-F8, Ctrl-F1..Ctrl-F8.
/// </summary>
public static class KeyCatalog
{
    private const ushort VK_F1 = 0x70;

    private static readonly Dictionary<string, EveKey> KeysByToken;

    static KeyCatalog()
    {
        KeysByToken = new Dictionary<string, EveKey>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i <= 8; i++)
        {
            ushort virtualKey = (ushort)(VK_F1 + (i - 1));

            Add(new EveKey($"F{i}", virtualKey, Ctrl: false, Alt: false));
            Add(new EveKey($"Alt-F{i}", virtualKey, Ctrl: false, Alt: true));
            Add(new EveKey($"Ctrl-F{i}", virtualKey, Ctrl: true, Alt: false));
        }
    }

    public static IReadOnlyCollection<string> AllTokens => KeysByToken.Keys.ToArray();

    public static bool TryParse(string token, out EveKey key)
    {
        key = null!;
        if (string.IsNullOrWhiteSpace(token)) return false;

        string normalized = token.Trim().Replace('+', '-');
        return KeysByToken.TryGetValue(normalized, out key!);
    }

    public static bool TryParseSequence(string input, out IReadOnlyList<EveKey> keys, out string? error)
    {
        var result = new List<EveKey>();
        keys = result;

        string[] parts = (input ?? string.Empty).Split(
            new[] { ' ', '\t', '\r', '\n', ',' },
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
        {
            error = "Последовательность пуста.";
            return false;
        }

        foreach (string part in parts)
        {
            if (!TryParse(part, out EveKey key))
            {
                error = $"Недопустимая клавиша: {part}";
                return false;
            }

            result.Add(key);
        }

        error = null;
        return true;
    }

    private static void Add(EveKey key) => KeysByToken[key.Token] = key;
}
