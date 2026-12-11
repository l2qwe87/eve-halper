namespace EveHalper.Host.Models;

public sealed class WindowStateData
{
    public double MainScale { get; set; }

    public double OverlayScale { get; set; }

    public int? KeyDelayMin { get; set; }

    public int? KeyDelayMax { get; set; }

    public int? WindowDelayMin { get; set; }

    public int? WindowDelayMax { get; set; }

    public WindowPlacement? Main { get; set; }

    public WindowPlacement? Overlay { get; set; }
}
