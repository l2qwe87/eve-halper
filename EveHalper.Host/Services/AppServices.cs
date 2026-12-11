using EveHalper.Host.Persistence;

namespace EveHalper.Host.Services;

public sealed class AppServices
{
    public AppServices(AppPaths paths)
    {
        Paths = paths;
        WindowState = new WindowStateStore(paths);
        Scenarios = new ScenarioStore(paths);
        KeySender = new KeySender();
        EveWindows = new EveWindowService();
        ScenarioRunner = new ScenarioRunner(WindowState, KeySender);
    }

    public AppPaths Paths { get; }

    public WindowStateStore WindowState { get; }

    public ScenarioStore Scenarios { get; }

    public IKeySender KeySender { get; }

    public EveWindowService EveWindows { get; }

    public ScenarioRunner ScenarioRunner { get; }
}
