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

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint Type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT Mouse;
        [FieldOffset(0)] public KEYBDINPUT Keyboard;
        [FieldOffset(0)] public HARDWAREINPUT Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint Msg;
        public ushort ParamL;
        public ushort ParamH;
    }

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    public static void SendBackground(IntPtr hwnd, EveKey key)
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
                PostKey(hwnd, VK_CONTROL, keyDown: true, system: false, context: false);
                SendKeyGlobal(VK_CONTROL, keyDown: true);
            }

            if (alt)
            {
                PostKey(hwnd, VK_MENU, keyDown: true, system: true, context: false);
                SendKeyGlobal(VK_MENU, keyDown: true);
            }

            // Даём системе обновить состояние модификаторов, чтобы игра
            // увидела их через GetAsyncKeyState, а не только из сообщений.
            if (hasModifiers)
                Thread.Sleep(30);

            PostKey(hwnd, key.VirtualKey, keyDown: true, system: alt, context: alt);
            PostKey(hwnd, key.VirtualKey, keyDown: false, system: alt, context: alt);

            if (hasModifiers)
                Thread.Sleep(40);
        }
        finally
        {
            if (alt)
            {
                SendKeyGlobal(VK_MENU, keyDown: false);
                PostKey(hwnd, VK_MENU, keyDown: false, system: true, context: true);
            }

            if (key.Ctrl)
            {
                SendKeyGlobal(VK_CONTROL, keyDown: false);
                PostKey(hwnd, VK_CONTROL, keyDown: false, system: false, context: false);
            }
        }
    }

    public static void SendSequence(
        IntPtr hwnd,
        IReadOnlyList<EveKey> keys,
        Action<int, EveKey>? onKey = null,
        int minDelayMs = 150,
        int maxDelayMs = 450)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            onKey?.Invoke(i, keys[i]);
            SendBackground(hwnd, keys[i]);

            if (i < keys.Count - 1)
            {
                int delay = RandomDelay(minDelayMs, maxDelayMs);
                if (delay > 0)
                    Thread.Sleep(delay);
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
        var input = new INPUT
        {
            Type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                Keyboard = new KEYBDINPUT
                {
                    VirtualKey = virtualKey,
                    ScanCode = 0,
                    Flags = keyDown ? 0 : KEYEVENTF_KEYUP,
                    Time = 0,
                    ExtraInfo = IntPtr.Zero
                }
            }
        };

        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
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
