using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EveHalper.Host.Models;
using EveHalper.Host.Persistence;

namespace EveHalper.Host.Services;

public sealed class ScenarioRunner
{
    private readonly WindowStateStore _stateStore;
    private readonly IKeySender _keySender;

    public ScenarioRunner(WindowStateStore stateStore, IKeySender keySender)
    {
        _stateStore = stateStore;
        _keySender = keySender;
    }

    public async Task RunAsync(
        Scenario scenario,
        IReadOnlyList<CharacterTarget> targets,
        IProgress<ScenarioProgress> progress,
        CancellationToken cancellationToken)
    {
        int keyDelayMin = _stateStore.KeyDelayMin;
        int keyDelayMax = _stateStore.KeyDelayMax;
        int windowDelayMin = _stateStore.WindowDelayMin;
        int windowDelayMax = _stateStore.WindowDelayMax;

        for (int i = 0; i < targets.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int characterIndex = i;
            CharacterTarget target = targets[i];

            await _keySender.SendSequenceAsync(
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
                keyDelayMax,
                cancellationToken).ConfigureAwait(false);

            if (characterIndex < targets.Count - 1)
            {
                int delay = RandomDelay(windowDelayMin, windowDelayMax);
                if (delay > 0)
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static int RandomDelay(int min, int max)
    {
        min = Math.Max(0, min);
        max = Math.Max(min, max);
        return min == max ? min : Random.Shared.Next(min, max + 1);
    }
}
