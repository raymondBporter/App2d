using App2d;
using App2d.Core.Hosting;
using App2d.Simulation.Crossing;

int port = CrossingLink.DefaultPort;
if (args is not ([] or ["--wild"] or ["--wild", _] or ["--level", _] or ["--crossing"] or ["--host"] or ["--host", _] or ["--join", _]) ||
    args is ["--host", var requestedPort] && (!int.TryParse(requestedPort, out port) || port is < 1 or > 65535))
{
    Console.Error.WriteLine("Usage: App2d [--level <level> | --wild [level] | --crossing | --host [port] | --join <host[:port]>]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
var crossing = args is ["--crossing" or "--host" or "--join", ..];
using var link = args is ["--host", ..] ? CrossingLink.Host(port) :
                 args is ["--join", var address] ? CrossingLink.Join(address) : null;
if (link is { IsHost: true, Connected: false })
{
    System.Windows.Forms.MessageBox.Show(link.Status, "The Crossing");
    Environment.ExitCode = 1;
    return;
}

using var trail = args is ["--wild"] ? new RescueTrail() : null;
using var valley = crossing ? new RiverRoad() : null;
var options = new GameOptions
{
    Level = valley?.Manifest ?? trail?.Manifest ?? (args.Length == 2 ? args[1] : null),
    Wilds = crossing || args is ["--wild", ..],
    Rescue = trail is not null,
    Crossing = crossing,
    Link = link,
    CrossingSave = crossing && link is not { IsHost: false } ?
        Path.Combine(UserDataLocations.ForCurrentUser().Root, link == null ? "crossing.json" :
            port == CrossingLink.DefaultPort ? "crossing-lan.json" : $"crossing-lan-{port}.json") : null
};
using var host = new GameHost(new SideScrollerGame(options));
host.Run();
