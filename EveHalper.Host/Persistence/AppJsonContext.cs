using System.Text.Json.Serialization;
using EveHalper.Host.Models;

namespace EveHalper.Host.Persistence;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(ScenarioFile))]
[JsonSerializable(typeof(WindowStateData))]
internal partial class AppJsonContext : JsonSerializerContext
{
}
