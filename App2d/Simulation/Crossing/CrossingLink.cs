using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace App2d.Simulation.Crossing;

/// <summary>A single tick of intent. Buttons are held, Action is a one-shot request. The host owns all state.</summary>
public readonly record struct CrossingInput(float MoveX = 0, float MoveY = 0, int Buttons = 0, int Action = 0)
{
    internal bool Valid => MoveX is >= -1 and <= 1 && MoveY is >= -1 and <= 1 &&
                           Buttons is >= 0 and <= ushort.MaxValue && Action is >= 0 and <= 64;
}

/// <summary>
/// One authoritative player and up to three guests on a trusted LAN. Only Host opens a listener.
/// The sockets never run on the game thread. Guests send only signed axes, buttons and actions.
/// The host assigns each connection its slot and sends complete snapshots, so old frames may be skipped.
/// This is an unauthenticated local playtest protocol. Do not forward its port to the Internet.
/// </summary>
public sealed class CrossingLink : IDisposable
{
    public const int DefaultPort = 37521;
    public const int MaxSnapshotBytes = 1024 * 1024;
    private const int MaxGuests = 3;
    private const int InputBytes = 16;
    private const int Version = 0x31433241; // A2C1, little endian
    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly TcpListener? _listener;
    private readonly Peer?[] _slots = new Peer?[MaxGuests];
    private ImmutableArray<int> _guestIds = [];
    private readonly Channel<CrossingInput> _outgoing = Channel.CreateBounded<CrossingInput>(
        new BoundedChannelOptions(32) { FullMode = BoundedChannelFullMode.DropOldest });
    private TcpClient? _server;
    private byte[]? _snapshot;
    private volatile string _status;
    private volatile int _localId = -1;
    private bool _disposed;

    private sealed class Peer(TcpClient socket)
    {
        public TcpClient Socket { get; } = socket;
        public bool Ready;
        public readonly Channel<byte[]> Frames = Channel.CreateBounded<byte[]>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });
        public readonly Queue<CrossingInput> Pending = new();
        public CrossingInput Last;
        public long ReceivedAt;
    }

    private CrossingLink(bool host, int port)
    {
        IsHost = host;
        Port = port;
        _status = "Connecting...";
        if (host) _listener = new TcpListener(IPAddress.Any, port);
    }

    public bool IsHost { get; }
    public int Port { get; private set; }
    public int LocalId => _localId;
    public bool Connected => _localId >= 0;
    public string Status => _status;

    /// <summary>Slots become visible only after a successful protocol handshake.</summary>
    public ImmutableArray<int> GuestIds
    {
        get
        {
            lock (_gate) return _guestIds;
        }
    }

    public static CrossingLink Host(int port = DefaultPort)
    {
        if (port is < 0 or > 65535) return new(true, 0) { _status = "Invalid LAN port" };
        var link = new CrossingLink(true, port);
        try
        {
            link._listener!.Start(MaxGuests);
            link.Port = ((IPEndPoint)link._listener.LocalEndpoint).Port;
            link._localId = 0;
            link.UpdateHostStatus();
            _ = link.AcceptAsync(link._stop.Token);
        }
        catch (SocketException)
        {
            link._listener?.Stop();
            link._status = $"Cannot host on port {port}";
        }
        return link;
    }

    public static CrossingLink Join(string address)
    {
        var parts = address.Trim().Split(':');
        int port = DefaultPort;
        if (parts.Length > 2 || Uri.CheckHostName(parts[0]) is not (UriHostNameType.Dns or UriHostNameType.IPv4)
            || parts.Length == 2 && (!int.TryParse(parts[1], out port) || port is < 1 or > 65535))
            return new(false, 0) { _status = "Use host or host:port" };
        var link = new CrossingLink(false, port) { _server = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true } };
        _ = link.ConnectAsync(parts[0], link._stop.Token);
        return link;
    }

    /// <summary>Non-blocking guest input. No positions, inventory or player IDs cross this boundary.</summary>
    public void Send(CrossingInput command)
    {
        if (!IsHost && Connected && command.Valid) _outgoing.Writer.TryWrite(command);
    }

    /// <summary>Consume at most one tick per player per host tick. Never repeat a single-tap action.</summary>
    public CrossingInput Read(int guestId)
    {
        lock (_gate)
        {
            if (guestId is < 1 or > MaxGuests || _slots[guestId - 1] is not { Ready: true } peer)
                return default;
            if (peer.Pending.TryDequeue(out var command))
            {
                peer.Last = command with { Action = 0 };
                return command;
            }
            return Environment.TickCount64 - peer.ReceivedAt > 200 ? default : peer.Last;
        }
    }

    /// <summary>Enqueue one complete snapshot for all active peers. Each slow peer keeps only the newest.</summary>
    public void Publish(byte[] snapshot)
    {
        if (!IsHost || !Connected || snapshot.Length is 0 or > MaxSnapshotBytes) return;
        lock (_gate)
        {
            byte[]? frame = null;
            foreach (var peer in _slots)
            {
                if (peer is not { Ready: true }) continue;
                if (frame == null)
                {
                    frame = new byte[snapshot.Length + 4];
                    BinaryPrimitives.WriteInt32LittleEndian(frame, snapshot.Length);
                    snapshot.CopyTo(frame, 4);
                }
                peer.Frames.Writer.TryWrite(frame);
            }
        }
    }

    public byte[]? Receive() => Interlocked.Exchange(ref _snapshot, null);

    // Rebuild the snapshot when membership changes, so the game can read it every tick.
    private void UpdateHostStatus()
    {
        var ids = ImmutableArray.CreateBuilder<int>(MaxGuests);
        for (int i = 0; i < _slots.Length; ++i)
            if (_slots[i] is { Ready: true }) ids.Add(i + 1);
        _guestIds = ids.ToImmutable();
        _status = $"LAN host {Port}  |  {_guestIds.Length + 1}/4 players";
    }

    private async Task AcceptAsync(CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                var client = await _listener!.AcceptTcpClientAsync(stop).ConfigureAwait(false);
                lock (_gate)
                {
                    var slot = Array.IndexOf(_slots, null);
                    if (_disposed || slot < 0)
                    {
                        client.Dispose();
                        continue;
                    }
                    var peer = new Peer(client);
                    _slots[slot] = peer;
                    _ = ServeAsync(peer, slot, stop);
                }
            }
        }
        catch (Exception e) when (ConnectionEnded(e))
        {
            if (!stop.IsCancellationRequested)
            {
                Dispose();
                _status = "LAN host stopped";
            }
        }
    }

    private static bool ConnectionEnded(Exception e) =>
        e is IOException or SocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException;

    private async Task ServeAsync(Peer peer, int slot, CancellationToken stop)
    {
        using var closing = CancellationTokenSource.CreateLinkedTokenSource(stop);
        Task sender = Task.CompletedTask;
        try
        {
            var socket = peer.Socket;
            socket.NoDelay = true;
            var stream = socket.GetStream();
            var packet = new byte[InputBytes];
            closing.CancelAfter(TimeSpan.FromSeconds(5));
            await stream.ReadExactlyAsync(packet.AsMemory(0, 4), closing.Token).ConfigureAwait(false);
            if (BinaryPrimitives.ReadInt32LittleEndian(packet) != Version) return;
            BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4), slot + 1);
            await stream.WriteAsync(packet.AsMemory(0, 8), closing.Token).ConfigureAwait(false);
            closing.CancelAfter(Timeout.Infinite);
            lock (_gate)
            {
                if (_disposed) return;
                peer.Ready = true;
                UpdateHostStatus();
            }
            sender = ForwardFramesAsync(stream, peer, closing);
            uint next = 1;
            while (!closing.IsCancellationRequested)
            {
                await stream.ReadExactlyAsync(packet, closing.Token).ConfigureAwait(false);
                if (BinaryPrimitives.ReadUInt32LittleEndian(packet) != next++) return;
                var input = new CrossingInput(
                    BinaryPrimitives.ReadSingleLittleEndian(packet.AsSpan(4)),
                    BinaryPrimitives.ReadSingleLittleEndian(packet.AsSpan(8)),
                    BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(12)),
                    BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(14)));
                if (!input.Valid) return;
                lock (_gate)
                {
                    // Retain brief presses even when several TCP frames arrive in the same tick.
                    // Bound the backlog so a paused host cannot return to minutes of stale actions.
                    if (peer.Pending.Count >= 12) peer.Pending.Dequeue();
                    peer.Pending.Enqueue(input);
                    peer.ReceivedAt = Environment.TickCount64;
                }
            }
        }
        catch (Exception e) when (ConnectionEnded(e)) { }
        finally
        {
            await closing.CancelAsync().ConfigureAwait(false);
            peer.Socket.Dispose();
            lock (_gate)
            {
                _slots[slot] = null;
                if (!_disposed) UpdateHostStatus();
            }
            await sender.ConfigureAwait(false);
        }
    }

    private static async Task ForwardFramesAsync(NetworkStream stream, Peer peer, CancellationTokenSource closing)
    {
        try
        {
            await foreach (var frame in peer.Frames.Reader.ReadAllAsync(closing.Token).ConfigureAwait(false))
                await stream.WriteAsync(frame, closing.Token).ConfigureAwait(false);
        }
        catch (Exception e) when (ConnectionEnded(e))
        {
            await closing.CancelAsync().ConfigureAwait(false);
        }
    }

    private async Task ConnectAsync(string host, CancellationToken stop)
    {
        using var closing = CancellationTokenSource.CreateLinkedTokenSource(stop);
        Task sender = Task.CompletedTask;
        try
        {
            var socket = _server!;
            closing.CancelAfter(TimeSpan.FromSeconds(6));
            await socket.ConnectAsync(host, Port, closing.Token).ConfigureAwait(false);
            var stream = socket.GetStream();
            var header = new byte[8];
            BinaryPrimitives.WriteInt32LittleEndian(header, Version);
            await stream.WriteAsync(header.AsMemory(0, 4), closing.Token).ConfigureAwait(false);
            await stream.ReadExactlyAsync(header, closing.Token).ConfigureAwait(false);
            int id = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4));
            if (BinaryPrimitives.ReadInt32LittleEndian(header) != Version || id is < 1 or > MaxGuests) return;
            closing.CancelAfter(Timeout.Infinite);
            lock (_gate)
            {
                if (_disposed) return;
                _localId = id;
                _status = $"LAN guest {id}";
            }
            sender = ForwardInputAsync(stream, closing);
            while (!closing.IsCancellationRequested)
            {
                await stream.ReadExactlyAsync(header.AsMemory(0, 4), closing.Token).ConfigureAwait(false);
                int length = BinaryPrimitives.ReadInt32LittleEndian(header);
                if (length is < 1 or > MaxSnapshotBytes) return;
                var bytes = new byte[length];
                await stream.ReadExactlyAsync(bytes, closing.Token).ConfigureAwait(false);
                Interlocked.Exchange(ref _snapshot, bytes);
            }
        }
        catch (Exception e) when (ConnectionEnded(e)) { }
        finally
        {
            await closing.CancelAsync().ConfigureAwait(false);
            _server!.Dispose();
            lock (_gate)
            {
                if (!_disposed) _status = Connected ? "Host disconnected" : "Cannot join. Check host and slots.";
                _localId = -1;
            }
            await sender.ConfigureAwait(false);
        }
    }

    private async Task ForwardInputAsync(NetworkStream stream, CancellationTokenSource closing)
    {
        var bytes = new byte[InputBytes];
        uint seq = 0;
        try
        {
            await foreach (var command in _outgoing.Reader.ReadAllAsync(closing.Token).ConfigureAwait(false))
            {
                BinaryPrimitives.WriteUInt32LittleEndian(bytes, ++seq);
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(4), command.MoveX);
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(8), command.MoveY);
                BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(12), (ushort)command.Buttons);
                BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(14), (ushort)command.Action);
                await stream.WriteAsync(bytes, closing.Token).ConfigureAwait(false);
            }
        }
        catch (Exception e) when (ConnectionEnded(e))
        {
            await closing.CancelAsync().ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _guestIds = [];
            _localId = -1;
            _status = "Offline";
        }
        _stop.Cancel();
        _listener?.Stop();
        _server?.Dispose();
        lock (_gate)
        {
            foreach (var peer in _slots)
            {
                if (peer == null) continue;
                peer.Ready = false;
                peer.Socket.Dispose();
            }
        }
        _stop.Dispose();
    }
}
