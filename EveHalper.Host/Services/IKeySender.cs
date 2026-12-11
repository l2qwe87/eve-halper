using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EveHalper.Host.Models;

namespace EveHalper.Host.Services;

public interface IKeySender
{
    Task SendSequenceAsync(
        IntPtr hwnd,
        IReadOnlyList<EveKey> keys,
        Action<int, EveKey>? onKey,
        int minDelayMs,
        int maxDelayMs,
        CancellationToken cancellationToken);
}
