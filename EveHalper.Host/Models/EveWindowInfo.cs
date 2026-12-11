using System;

namespace EveHalper.Host.Models;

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
