using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EveHalper.Host;

public sealed record ScenarioProgress(
    string ScenarioName,
    string CharacterName,
    int CharacterIndex,
    int CharacterCount,
    string KeyToken,
    int KeyIndex,
    int KeyCount);

public static class ScenarioExecutor
{
    public static Task RunAsync(
        Scenario scenario,
        IReadOnlyList<CharacterItem> targets,
        IProgress<ScenarioProgress> progress)
    {
        return Task.Run(() =>
        {
            for (int i = 0; i < targets.Count; i++)
            {
                int characterIndex = i;
                CharacterItem target = targets[i];

                KeySender.SendSequence(target.Handle, scenario.Keys, (keyIndex, key) =>
                {
                    progress.Report(new ScenarioProgress(
                        scenario.Name,
                        target.Name,
                        characterIndex,
                        targets.Count,
                        key.Token,
                        keyIndex,
                        scenario.Keys.Count));
                });

                // Пауза между персонажами: 500-1500 мс.
                if (characterIndex < targets.Count - 1)
                    Thread.Sleep(Random.Shared.Next(500, 1501));
            }
        });
    }
}
