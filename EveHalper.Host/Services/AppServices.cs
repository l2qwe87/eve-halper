using EveHalper.Host.Persistence;

namespace EveHalper.Host.Services;

public sealed class AppServices
{
    public AppServices(AppPaths paths)
        : this(paths, new KeySender())
    {
    }

    public AppServices(AppPaths paths, IKeySender keySender)
    {
        ArgumentNullException.ThrowIfNull(keySender);

        Paths = paths;
        KeySender = keySender;
        WindowState = new WindowStateStore(paths);
        Scenarios = new ScenarioStore(paths);
        EveWindows = new EveWindowService();
        ScenarioRunner = new ScenarioRunner(WindowState, keySender);
    }

    public AppPaths Paths { get; }

    public WindowStateStore WindowState { get; }

    public ScenarioStore Scenarios { get; }

    public IKeySender KeySender { get; }

    public EveWindowService EveWindows { get; }

    public ScenarioRunner ScenarioRunner { get; }
}
