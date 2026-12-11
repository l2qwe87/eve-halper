using System.Linq;
using EveHalper.Host.Services;

namespace EveHalper.Tests;

public sealed class KeyCatalogTests
{
    [Theory]
    [InlineData("F1", "F1", false, false)]
    [InlineData("alt-f2", "Alt-F2", false, true)]
    [InlineData("Ctrl+F3", "Ctrl-F3", true, false)]
    public void TryParse_NormalizesToken(string input, string expectedToken, bool ctrl, bool alt)
    {
        Assert.True(KeyCatalog.TryParse(input, out var key));

        Assert.Equal(expectedToken, key.Token);
        Assert.Equal(ctrl, key.Ctrl);
        Assert.Equal(alt, key.Alt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("F9")]
    [InlineData("Alt-")]
    public void TryParse_RejectsInvalidToken(string input) =>
        Assert.False(KeyCatalog.TryParse(input, out _));

    [Fact]
    public void TryParseSequence_SplitsWhitespaceAndCommas()
    {
        Assert.True(KeyCatalog.TryParseSequence("F1, Alt-F2\nCtrl-F3", out var keys, out string? error));

        Assert.Null(error);
        Assert.Equal(new[] { "F1", "Alt-F2", "Ctrl-F3" }, keys.Select(k => k.Token));
    }

    [Fact]
    public void TryParseSequence_RejectsEmptyInput()
    {
        Assert.False(KeyCatalog.TryParseSequence(" \r\n\t", out _, out string? error));
        Assert.NotNull(error);
    }

    [Fact]
    public void TryParseSequence_ReportsUnknownToken()
    {
        Assert.False(KeyCatalog.TryParseSequence("F1 F9", out _, out string? error));
        Assert.Contains("F9", error);
    }

    [Fact]
    public void AllTokens_ContainsEverySupportedCombination() =>
        Assert.Equal(24, KeyCatalog.AllTokens.Count);
}
