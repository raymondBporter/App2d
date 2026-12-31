using App2d;
using App2d.Core.Hosting;

if (args is not ([] or [_] or ["--level", _]))
{
    Console.Error.WriteLine("Usage: App2d.Stampede [[--level] <level>]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
var level = args.Length == 0 ? null : args[^1];
using var host = new GameHost(new StampedeGame(new StampedeOptions { Level = level }));
host.Run();
