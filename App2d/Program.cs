using App2d;
using App2d.Core.Hosting;

// App2d                 plays the opened world from the saved game.
// App2d --level <name>  plays one level on its own: a folder under Assets/Static/levels, or the path of a world.json.
var level = args is ["--level", var name] ? name : null;
if (args.Length > 0 && level is null)
{
    Console.Error.WriteLine("Usage: App2d [--level <name or path to world.json>]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
using var host = new GameHost(new SideScrollerGame(new GameOptions { Level = level }));
host.Run();
