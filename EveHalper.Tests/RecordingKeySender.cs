using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EveHalper.Host.Models;
using EveHalper.Host.Services;

namespace EveHalper.Tests;

internal sealed class RecordingKeySender : IKeySender
{
    public List<(IntPtr Handle, string Token)> Sent { get; } = new();

    public Exception? ExceptionToThrow { get; set; }

    public Task SendSequenceAsync(
        IntPtr hwnd,
        IReadOnlyList<EveKey> keys,
        Action<int, EveKey>? onKey,
        int minDelayMs,
        int maxDelayMs,
        CancellationToken cancellationToken)
    {
        if (ExceptionToThrow is not null)
            throw ExceptionToThrow;

        for (int i = 0; i < keys.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Sent.Add((hwnd, keys[i].Token));
            onKey?.Invoke(i, keys[i]);
        }

        return Task.CompletedTask;
    }
}
