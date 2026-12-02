using System.Runtime.InteropServices;
using System.Threading;

public static class KeySender
{
    public const ushort VK_F1 = 0x70;

    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_MENU = 0x12;

    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_KEYUP = 0x0101;
    private const uint WM_SYSKEYDOWN = 0x0104;
    private const uint WM_SYSKEYUP = 0x0105;
    private const uint MAPVK_VK_TO_VSC = 0;

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    public static void SendBackground(IntPtr hwnd, EveKey key)
    {
        // Alt+F1..F8 приходят в окно как системные клавиши (WM_SYSKEY*),
        // а не как обычные WM_KEY*. Поэтому для комбинаций с Alt используем
        // системные сообщения и выставляем context-бит (Alt нажат).
        bool alt = key.Alt;

        if (key.Ctrl)
            PostKey(hwnd, VK_CONTROL, keyDown: true, system: false, context: false);

        if (alt)
            PostKey(hwnd, VK_MENU, keyDown: true, system: true, context: false);

        PostKey(hwnd, key.VirtualKey, keyDown: true, system: alt, context: alt);
        PostKey(hwnd, key.VirtualKey, keyDown: false, system: alt, context: alt);

        if (alt)
            PostKey(hwnd, VK_MENU, keyDown: false, system: true, context: true);

        if (key.Ctrl)
            PostKey(hwnd, VK_CONTROL, keyDown: false, system: false, context: false);
    }

    public static void SendSequence(IntPtr hwnd, IReadOnlyList<EveKey> keys, Action<int, EveKey>? onKey = null)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            onKey?.Invoke(i, keys[i]);
            SendBackground(hwnd, keys[i]);

            // Пауза между нажатиями внутри сценария: 300-900 мс.
            if (i < keys.Count - 1)
                Thread.Sleep(Random.Shared.Next(300, 901));
        }
    }

    private static void PostKey(IntPtr hwnd, ushort virtualKey, bool keyDown, bool system, bool context)
    {
        uint message = system
            ? (keyDown ? WM_SYSKEYDOWN : WM_SYSKEYUP)
            : (keyDown ? WM_KEYDOWN : WM_KEYUP);

        PostMessage(hwnd, message, (IntPtr)virtualKey, MakeLParam(virtualKey, keyUp: !keyDown, context));
    }

    private static IntPtr MakeLParam(ushort virtualKey, bool keyUp, bool context)
    {
        // lParam: scan-код в битах 16-23, бит 29 = context (Alt нажат),
        // бит 30 = предыдущее состояние, бит 31 = отпускание клавиши.
        uint scanCode = MapVirtualKey(virtualKey, MAPVK_VK_TO_VSC);
        uint lParam = 1u | (scanCode << 16);

        if (context)
            lParam |= 1u << 29;

        if (keyUp)
            lParam |= (1u << 30) | (1u << 31);

        return unchecked((IntPtr)(int)lParam);
    }
}
