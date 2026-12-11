using System;
using System.Threading;
using System.Threading.Tasks;
using EveHalper.Host.Models;
using EveHalper.Host.Persistence;
using EveHalper.Host.Services;

namespace EveHalper.Tests;

public sealed class ScenarioRunnerTests
{
    [Fact]
    public async Task RunAsync_SendsEveryKeyForEveryTarget()
    {
        using var temp = new TempDirectory();
        var sender = new RecordingKeySender();
        var runner = CreateRunner(temp, sender);
        var progress = new Progress<ScenarioProgress>(_ => { });
        var targets = new[]
        {
            new CharacterTarget("A", new IntPtr(11)),
            new CharacterTarget("B", new IntPtr(22))
        };

        await runner.RunAsync(
            TestData.Scenario("Run", "F1 Alt-F2"),
            targets,
            progress,
            CancellationToken.None);

        Assert.Equal(4, sender.Sent.Count);
        Assert.Equal(new IntPtr(11), sender.Sent[0].Handle);
        Assert.Equal("F1", sender.Sent[0].Token);
        Assert.Equal(new IntPtr(11), sender.Sent[1].Handle);
        Assert.Equal("Alt-F2", sender.Sent[1].Token);
        Assert.Equal(new IntPtr(22), sender.Sent[2].Handle);
        Assert.Equal(new IntPtr(22), sender.Sent[3].Handle);
    }

    [Fact]
    public async Task RunAsync_PropagatesSenderErrors()
    {
        using var temp = new TempDirectory();
        var sender = new RecordingKeySender { ExceptionToThrow = new InvalidOperationException("boom") };
        var runner = CreateRunner(temp, sender);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runner.RunAsync(
                TestData.Scenario("Run", "F1"),
                new[] { new CharacterTarget("A", new IntPtr(1)) },
                new Progress<ScenarioProgress>(_ => { }),
                CancellationToken.None));

        Assert.Equal("boom", exception.Message);
    }

    [Fact]
    public async Task RunAsync_ObservesCancellation()
    {
        using var temp = new TempDirectory();
        var sender = new RecordingKeySender();
        var runner = CreateRunner(temp, sender);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            runner.RunAsync(
                TestData.Scenario("Run", "F1"),
                new[] { new CharacterTarget("A", new IntPtr(1)) },
                new Progress<ScenarioProgress>(_ => { }),
                cancellation.Token));

        Assert.Empty(sender.Sent);
    }

    private static ScenarioRunner CreateRunner(TempDirectory temp, RecordingKeySender sender)
    {
        var state = new WindowStateStore(temp.Paths);
        state.SetKeyDelayRange(0, 0);
        state.SetWindowDelayRange(0, 0);
        return new ScenarioRunner(state, sender);
    }
}
