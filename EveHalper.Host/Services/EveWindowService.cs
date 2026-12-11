using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using EveHalper.Host.Interop;
using EveHalper.Host.Models;

namespace EveHalper.Host.Services;

public sealed class EveWindowService
{
    private const string EveTitlePrefix = "EVE - ";
    private const string EveProcessName = "ExeFile";

    public IReadOnlyList<EveWindowInfo> FindAllEveWindows()
    {
        var windows = new List<EveWindowInfo>();

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hWnd)) return true;
            if (!TryGetEveCharacterName(hWnd, out var characterName)) return true;

            windows.Add(new EveWindowInfo(hWnd, characterName));
            return true;
        }, IntPtr.Zero);

        return windows;
    }

    private static bool TryGetEveCharacterName(IntPtr hWnd, out string characterName)
    {
        characterName = string.Empty;

        var buffer = new StringBuilder(512);
        NativeMethods.GetWindowText(hWnd, buffer, buffer.Capacity);
        string title = buffer.ToString();

        // Заголовок окна EVE выглядит как "EVE - Имя персонажа"
        if (!title.StartsWith(EveTitlePrefix, StringComparison.OrdinalIgnoreCase))
            return false;

        NativeMethods.GetWindowThreadProcessId(hWnd, out uint processId);

        try
        {
            // Процесс EVE-клиента называется ExeFile.exe
            using Process process = Process.GetProcessById((int)processId);
            if (!process.ProcessName.Equals(EveProcessName, StringComparison.OrdinalIgnoreCase))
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
