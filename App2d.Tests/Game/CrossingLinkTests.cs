using App2d.Simulation.Crossing;

namespace App2d.Tests.Game;

public sealed class CrossingLinkTests
{
    private static async Task WaitFor(Func<bool> done)
    {
        var end = Environment.TickCount64 + 6000;
        while (!done())
        {
            Assert.True(Environment.TickCount64 < end, "Timed out waiting for loopback transport");
            await Task.Delay(5);
        }
    }

    private static CrossingLink Join(CrossingLink host) => CrossingLink.Join($"127.0.0.1:{host.Port}");

    [Fact]
    public async Task HostOwnsSlotsAndReceivesTapEdgesOnce()
    {
        using var host = CrossingLink.Host(0);
        Assert.True(host.Connected);
        Assert.True(host.Port > 0);
        Assert.Equal(0, host.LocalId);
        using var guest = Join(host);
        await WaitFor(() => guest.Connected && host.GuestIds.Length == 1);
        int id = guest.LocalId;
        Assert.Equal(id, Assert.Single(host.GuestIds));
        var press = new CrossingInput(.75f, -1, 0x8104, 64);
        var release = new CrossingInput(-.5f, 0, 1);
        guest.Send(press);
        guest.Send(release);
        CrossingInput first = default;
        await WaitFor(() => (first = host.Read(id)).Action != 0);
        Assert.Equal(press, first);
        await WaitFor(() => host.Read(id) == release);
        Assert.Equal(default, host.Read(0));
        Assert.Equal(default, host.Read(4));
        await WaitFor(() => host.Read(id) == default);
        Assert.True(guest.Connected);
    }

    [Fact]
    public async Task SnapshotIsImmutableAndBroadcastToAllThreeGuests()
    {
        using var host = CrossingLink.Host(0);
        using var a = Join(host);
        using var b = Join(host);
        using var c = Join(host);
        await WaitFor(() => a.Connected && b.Connected && c.Connected && host.GuestIds.Length == 3);
        Assert.Equal(new[] { 1, 2, 3 }, new[] { a.LocalId, b.LocalId, c.LocalId }.Order());
        var payload = new byte[50_000];
        new Random(49).NextBytes(payload);
        var expected = payload.ToArray();
        host.Publish(payload);
        Array.Clear(payload);
        foreach (var guest in new[] { a, b, c })
        {
            byte[]? arrived = null;
            await WaitFor(() => (arrived = guest.Receive()) != null);
            Assert.Equal(expected, arrived);
            Assert.Null(guest.Receive());
        }
        a.Send(new(Action: 2));
        b.Send(new(Action: 3));
        c.Send(new(Action: 4));
        await WaitFor(() => host.Read(a.LocalId).Action == 2);
        await WaitFor(() => host.Read(b.LocalId).Action == 3);
        await WaitFor(() => host.Read(c.LocalId).Action == 4);
        Assert.Null(host.Receive());
        Assert.Equal(0, host.Read(c.LocalId).Action);
        using var extra = Join(host);
        await WaitFor(() => extra.Status.StartsWith("Cannot join", StringComparison.Ordinal));
        Assert.False(extra.Connected);
        Assert.Equal(3, host.GuestIds.Length);
    }

    [Fact]
    public async Task DisconnectGivesBackSlotAndClearsInput()
    {
        using var host = CrossingLink.Host(0);
        using var first = Join(host);
        await WaitFor(() => first.Connected && host.GuestIds.Length == 1);
        int id = first.LocalId;
        first.Send(new(1, 0, 256, 2));
        await WaitFor(() => host.Read(id).Action == 2);
        first.Dispose();
        await WaitFor(() => host.GuestIds.Length == 0);
        using var second = Join(host);
        await WaitFor(() => second.Connected && host.GuestIds.Length == 1);
        Assert.Equal(id, second.LocalId);
        Assert.Equal(default, host.Read(id));
        host.Dispose();
        await WaitFor(() => !second.Connected);
        Assert.Empty(host.GuestIds);
    }

    [Fact]
    public async Task InvalidCommandsAndOversizeSnapshotsAreSkippedWithoutLosingNextTick()
    {
        using var host = CrossingLink.Host(0);
        using var guest = Join(host);
        await WaitFor(() => guest.Connected && host.GuestIds.Length == 1);
        CrossingInput[] invalid =
        [
            new(float.NaN), new(float.PositiveInfinity), new(0, -1.1f),
            new(Buttons: -1), new(Buttons: 65536), new(Action: -1), new(Action: 65)
        ];
        foreach (var command in invalid)
        {
            Assert.False(command.Valid);
            guest.Send(command);
        }
        guest.Send(new(1, 0, 1, 5));
        await WaitFor(() => host.Read(guest.LocalId).Action == 5);
        host.Publish([]);
        host.Publish(new byte[CrossingLink.MaxSnapshotBytes + 1]);
        host.Publish([12, 45, 67]);
        byte[]? frame = null;
        await WaitFor(() => (frame = guest.Receive()) != null);
        Assert.Equal(new byte[] { 12, 45, 67 }, frame);
    }

    [Fact]
    public void DuplicateHostFailsWithoutTakingOverPort()
    {
        using var owner = CrossingLink.Host(0);
        Assert.True(owner.Connected);
        using var second = CrossingLink.Host(owner.Port);
        Assert.False(second.Connected);
        Assert.True(owner.Connected);
    }

    [Fact]
    public void InvalidAddressesAndPortsNeverOpenASession()
    {
        using var empty = CrossingLink.Join("");
        using var badPort = CrossingLink.Join("localhost:0");
        using var badHost = CrossingLink.Host(65536);
        Assert.False(empty.Connected);
        Assert.False(badPort.Connected);
        Assert.False(badHost.Connected);
    }
}
