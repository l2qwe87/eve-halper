using System;
using System.Collections.Generic;
using EveHalper.Host.Models;
using EveHalper.Host.Services;

namespace EveHalper.Tests;

internal static class TestData
{
    public static IReadOnlyList<EveKey> Parse(string keysText)
    {
        if (!KeyCatalog.TryParseSequence(keysText, out var keys, out string? error))
            throw new InvalidOperationException(error);

        return keys;
    }

    public static Scenario Scenario(string name, string keysText) =>
        new(name, keysText, Parse(keysText));
}
