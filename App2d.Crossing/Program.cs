using App2d;
using App2d.Core.Hosting;
using App2d.Simulation.Crossing;

int port = CrossingLink.DefaultPort;
if (args is not ([] or ["--host"] or ["--host", _] or ["--join", _]) ||
    args is ["--host", var requestedPort] && (!int.TryParse(requestedPort, out port) || port is < 1 or > 65535))
{
    Console.Error.WriteLine("Usage: App2d.Crossing [--host [port] | --join <host[:port]>]");
    Environment.ExitCode = 2;
    return;
}

ApplicationConfiguration.Initialize();
using var link = args is ["--host", ..] ? CrossingLink.Host(port) :
                 args is ["--join", var address] ? CrossingLink.Join(address) : null;
if (link is { IsHost: true, Connected: false })
{
    System.Windows.Forms.MessageBox.Show(link.Status, "The Crossing");
    Environment.ExitCode = 1;
    return;
}

var save = link is not { IsHost: false }
    ? Path.Combine(UserDataLocations.ForCurrentUser().Root, link == null ? "crossing.json" :
        port == CrossingLink.DefaultPort ? "crossing-lan.json" : $"crossing-lan-{port}.json")
    : null;
using var host = new GameHost(new CrossingGame(new CrossingOptions { Link = link, CrossingSave = save }));
host.Run();
