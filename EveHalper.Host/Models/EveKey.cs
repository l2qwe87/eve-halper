namespace EveHalper.Host.Models;

public sealed record EveKey(string Token, ushort VirtualKey, bool Ctrl, bool Alt);
