using App2d;
using App2d.Core.Hosting;

var campaign = args.Length == 0;
var selectedWorld = args is ["--world", var worldPath] ? Path.GetFullPath(worldPath) : null;
if (!campaign && selectedWorld is null && args is not ["--playground"])
{
    Console.Error.WriteLine("Usage: App2d [--playground | --world <manifest>]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
var replay = false;
do
{
    var game = new SideScrollerGame(selectedWorld, campaign, replay);
    using var host = new GameHost(game);
    replay = false;
    game.ReplayRequested += () =>
    {
        if (!replay && Application.OpenForms[0] is { } window)
        {
            replay = true;
            window.BeginInvoke((Action)window.Close);
        }
    };
    host.Run();
}
while (replay);
