using App2d;
using App2d.Core.Hosting;

if (args is not ([] or ["--wild"] or ["--wild", _] or ["--level", _]))
{
    Console.Error.WriteLine("Usage: App2d [--level <name or path to world.json> | --wild [level]]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
using var trail = args is ["--wild"] ? new RescueTrail() : null;
var options = new GameOptions
{
    Level = trail?.Manifest ?? (args.Length == 2 ? args[1] : null),
    Wilds = args is ["--wild", ..],
    Rescue = trail is not null
};
using var host = new GameHost(new SideScrollerGame(options));
host.Run();
