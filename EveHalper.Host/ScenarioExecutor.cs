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
            int keyDelayMin = AppSettingsStore.KeyDelayMin;
            int keyDelayMax = AppSettingsStore.KeyDelayMax;
            int windowDelayMin = AppSettingsStore.WindowDelayMin;
            int windowDelayMax = AppSettingsStore.WindowDelayMax;

            for (int i = 0; i < targets.Count; i++)
            {
                int characterIndex = i;
                CharacterItem target = targets[i];

                KeySender.SendSequence(
                    target.Handle,
                    scenario.Keys,
                    (keyIndex, key) =>
                    {
                        progress.Report(new ScenarioProgress(
                            scenario.Name,
                            target.Name,
                            characterIndex,
                            targets.Count,
                            key.Token,
                            keyIndex,
                            scenario.Keys.Count));
                    },
                    keyDelayMin,
                    keyDelayMax);

                if (characterIndex < targets.Count - 1)
                {
                    int delay = RandomDelay(windowDelayMin, windowDelayMax);
                    if (delay > 0)
                        Thread.Sleep(delay);
                }
            }
        });
    }

    private static int RandomDelay(int min, int max)
    {
        min = Math.Max(0, min);
        max = Math.Max(min, max);
        return min == max ? min : Random.Shared.Next(min, max + 1);
    }
}
