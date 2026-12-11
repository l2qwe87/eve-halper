using System.Text.Json.Serialization;

namespace EveHalper.Host;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ScenarioFile))]
[JsonSerializable(typeof(WindowStateData))]
internal partial class AppJsonContext : JsonSerializerContext
{
}
