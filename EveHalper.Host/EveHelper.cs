using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

public sealed class EveWindowInfo
{
    public EveWindowInfo(IntPtr handle, string characterName)
    {
        Handle = handle;
        CharacterName = characterName;
    }

    public IntPtr Handle { get; }

    public string CharacterName { get; }

    public override string ToString() => CharacterName;
}

public static class EveHelper
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    private const string EveTitlePrefix = "EVE - ";
    private const string EveProcessName = "ExeFile";

    public static IReadOnlyList<EveWindowInfo> FindAllEveWindows()
    {
        var windows = new List<EveWindowInfo>();

        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd)) return true;
            if (!TryGetEveCharacterName(hWnd, out var characterName)) return true;

            windows.Add(new EveWindowInfo(hWnd, characterName));
            return true;
        }, IntPtr.Zero);

        return windows;
    }

    /// <summary>
    /// Ищет окно EVE по имени персонажа.
    /// </summary>
    public static IntPtr FindEveWindow(string characterName)
    {
        IntPtr found = IntPtr.Zero;

        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd)) return true;

            if (TryGetEveCharacterName(hWnd, out var name) &&
                name.Equals(characterName, StringComparison.OrdinalIgnoreCase))
            {
                found = hWnd;
                return false;
            }

            return true;
        }, IntPtr.Zero);

        return found;
    }

    private static bool TryGetEveCharacterName(IntPtr hWnd, out string characterName)
    {
        characterName = string.Empty;

        var sb = new StringBuilder(512);
        GetWindowText(hWnd, sb, sb.Capacity);
        string title = sb.ToString();

        // Заголовок окна EVE выглядит как "EVE - Имя персонажа"
        if (!title.StartsWith(EveTitlePrefix, StringComparison.OrdinalIgnoreCase))
            return false;

        GetWindowThreadProcessId(hWnd, out uint pid);
        try
        {
            // Процесс EVE-клиента называется ExeFile.exe
            var proc = Process.GetProcessById((int)pid);
            if (!proc.ProcessName.Equals(EveProcessName, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        catch
        {
            // Процесс мог успеть завершиться - пропускаем
            return false;
        }

        characterName = title.Substring(EveTitlePrefix.Length).Trim();
        return characterName.Length > 0;
    }
}
