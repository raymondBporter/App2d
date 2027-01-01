using App2d;
using App2d.Core.Hosting;
using App2d.WorldGeneration;

if (args is ["--generate-overworld", var layout, var output, var seed] && ulong.TryParse(seed, out var number))
{
    WorldFolder.GenerateOverworld(output, number, layout);
    return;
}

if (args is not ([] or ["--level", _]))
{
    Console.Error.WriteLine("Usage: App2d [--level <level> | --generate-overworld <layout> <new-folder> <seed>]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
using var host = new GameHost(new SideScrollerGame(new GameOptions { Level = args.Length == 2 ? args[1] : null }));
host.Run();
