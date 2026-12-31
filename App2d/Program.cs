using App2d;
using App2d.Core.Hosting;

if (args is not ([] or ["--level", _]))
{
    Console.Error.WriteLine("Usage: App2d [--level <level>]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
using var host = new GameHost(new SideScrollerGame(new GameOptions { Level = args.Length == 2 ? args[1] : null }));
host.Run();
