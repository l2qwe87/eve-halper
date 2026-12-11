using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EveHalper.Host.Interop;
using EveHalper.Host.Models;

namespace EveHalper.Host.Services;

public sealed class KeySender : IKeySender
{
    public async Task SendSequenceAsync(
        IntPtr hwnd,
        IReadOnlyList<EveKey> keys,
        Action<int, EveKey>? onKey,
        int minDelayMs,
        int maxDelayMs,
        CancellationToken cancellationToken)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            onKey?.Invoke(i, keys[i]);
            await SendBackgroundAsync(hwnd, keys[i], cancellationToken).ConfigureAwait(false);

            if (i < keys.Count - 1)
            {
                int delay = RandomDelay(minDelayMs, maxDelayMs);
                if (delay > 0)
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static async Task SendBackgroundAsync(IntPtr hwnd, EveKey key, CancellationToken cancellationToken)
    {
        // Alt+F1..F8 приходят в окно как системные клавиши (WM_SYSKEY*),
        // а не как обычные WM_KEY*. Поэтому для комбинаций с Alt используем
        // системные сообщения и выставляем context-бит (Alt нажат).
        bool alt = key.Alt;
        bool hasModifiers = key.Ctrl || alt;

        try
        {
            if (key.Ctrl)
            {
                PostKey(hwnd, NativeMethods.VK_CONTROL, keyDown: true, system: false, context: false);
                SendKeyGlobal(NativeMethods.VK_CONTROL, keyDown: true);
            }

            if (alt)
            {
                PostKey(hwnd, NativeMethods.VK_MENU, keyDown: true, system: true, context: false);
                SendKeyGlobal(NativeMethods.VK_MENU, keyDown: true);
            }

            // Даём системе обновить состояние модификаторов, чтобы игра
            // увидела их через GetAsyncKeyState, а не только из сообщений.
            if (hasModifiers)
                await Task.Delay(30, cancellationToken).ConfigureAwait(false);

            PostKey(hwnd, key.VirtualKey, keyDown: true, system: alt, context: alt);
            PostKey(hwnd, key.VirtualKey, keyDown: false, system: alt, context: alt);

            if (hasModifiers)
                await Task.Delay(40, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (alt)
            {
                SendKeyGlobal(NativeMethods.VK_MENU, keyDown: false);
                PostKey(hwnd, NativeMethods.VK_MENU, keyDown: false, system: true, context: true);
            }

            if (key.Ctrl)
            {
                SendKeyGlobal(NativeMethods.VK_CONTROL, keyDown: false);
                PostKey(hwnd, NativeMethods.VK_CONTROL, keyDown: false, system: false, context: false);
            }
        }
    }

    private static int RandomDelay(int min, int max)
    {
        min = Math.Max(0, min);
        max = Math.Max(min, max);
        return min == max ? min : Random.Shared.Next(min, max + 1);
    }

    private static void SendKeyGlobal(ushort virtualKey, bool keyDown)
    {
        var input = new NativeMethods.INPUT
        {
            Type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.InputUnion
            {
                Keyboard = new NativeMethods.KEYBDINPUT
                {
                    VirtualKey = virtualKey,
                    ScanCode = 0,
                    Flags = keyDown ? 0 : NativeMethods.KEYEVENTF_KEYUP,
                    Time = 0,
                    ExtraInfo = IntPtr.Zero
                }
            }
        };

        NativeMethods.SendInput(1, new[] { input }, Marshal.SizeOf<NativeMethods.INPUT>());
    }

    private static void PostKey(IntPtr hwnd, ushort virtualKey, bool keyDown, bool system, bool context)
    {
        uint message = system
            ? (keyDown ? NativeMethods.WM_SYSKEYDOWN : NativeMethods.WM_SYSKEYUP)
            : (keyDown ? NativeMethods.WM_KEYDOWN : NativeMethods.WM_KEYUP);

        NativeMethods.PostMessage(hwnd, message, (IntPtr)virtualKey, MakeLParam(virtualKey, keyUp: !keyDown, context));
    }

    private static IntPtr MakeLParam(ushort virtualKey, bool keyUp, bool context)
    {
        // lParam: scan-код в битах 16-23, бит 29 = context (Alt нажат),
        // бит 30 = предыдущее состояние, бит 31 = отпускание клавиши.
        uint scanCode = NativeMethods.MapVirtualKey(virtualKey, NativeMethods.MAPVK_VK_TO_VSC);
        uint lParam = 1u | (scanCode << 16);

        if (context)
            lParam |= 1u << 29;

        if (keyUp)
            lParam |= (1u << 30) | (1u << 31);

        return unchecked((IntPtr)(int)lParam);
    }
}
