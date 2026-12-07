using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace Yaesu_Web_Control.Services.Sdr;

/// <summary>
/// Binary WebSocket broadcast for SDR spectrum frames (/ws/spectrum).
///
/// Each binary frame is:
///   [0]     byte   sdrId ('A' or 'B')
///   [1]     byte   flags (bit 0 = rfOrdered)
///   [2..3]  ushort reserved (0)
///   [4..11] int64  centreHz (LE)
///   [12..19]int64  spanHz (LE)
///   [20..]  int16[] bins in tenths of a dB (LE)
///
/// Clients send short UTF-8 subscription strings ("A", "B", "AB", or "") to choose
/// which streams they receive. Each client keeps only the newest pending frame per VFO,
/// so a slow browser drops intermediate frames rather than building a backlog or blocking
/// other clients. Buffers are pooled via ArrayPool to avoid LOH churn.
/// </summary>
public sealed class SpectrumStreamService
{
    public const int HeaderBytes = 20;

    private readonly ConcurrentDictionary<int, ClientSlot> _clients = new();
    private int _nextId;

    /// <summary>A client whose one send takes longer than this is dropped.</summary>
    public TimeSpan SendTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public int ClientCount => _clients.Count;

    /// <summary>
    /// Most simultaneous /ws/spectrum clients (each holds up to two pending frames of ~130 KB).
    /// More are refused with 503; the page then falls back to SignalR.
    /// </summary>
    public int MaxClients { get; set; } = 32;

    public bool HasSubscribers(string vfo)
    {
        int bit = vfo == "B" ? 2 : 1;
        foreach (var c in _clients.Values)
            if ((c.Mask & bit) != 0) return true;
        return false;
    }

    /// <summary>
    /// Publishes one packed int16 LE spectrum frame to all binary WebSocket subscribers
    /// currently subscribed to <paramref name="vfo"/>. Synchronous, non-blocking, and
    /// zero-allocation when no client is subscribed.
    /// </summary>
    public void Publish(string vfo, long centreHz, long spanHz, bool rfOrdered, ReadOnlySpan<byte> packedInt16Le)
    {
        int idx = vfo == "B" ? 1 : 0;
        int bit = idx == 1 ? 2 : 1;
        if (_clients.IsEmpty) return;

        // Collect active targets first so we do not rent/copy if nobody wants this VFO.
        List<ClientSlot>? targets = null;
        foreach (var c in _clients.Values)
        {
            if ((c.Mask & bit) != 0)
            {
                targets ??= new List<ClientSlot>(4);
                targets.Add(c);
            }
        }
        if (targets is null) return;

        int totalLen = HeaderBytes + packedInt16Le.Length;
        byte[] buf = ArrayPool<byte>.Shared.Rent(totalLen);
        buf[0] = (byte)(idx == 1 ? 'B' : 'A');
        buf[1] = (byte)(rfOrdered ? 1 : 0);
        buf[2] = 0;
        buf[3] = 0;
        BinaryPrimitives.WriteInt64LittleEndian(buf.AsSpan(4, 8), centreHz);
        BinaryPrimitives.WriteInt64LittleEndian(buf.AsSpan(12, 8), spanHz);
        packedInt16Le.CopyTo(buf.AsSpan(HeaderBytes));

        var frame = new PooledFrame(buf, totalLen, targets.Count + 1);
        for (int i = 0; i < targets.Count; i++)
            targets[i].Enqueue(idx, frame);
        frame.Release();
    }

    public async Task HandleWebSocketAsync(HttpContext ctx)
    {
        if (!ctx.WebSockets.IsWebSocketRequest)
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        // A page from another site may not read the spectrum through the visitor's browser.
        if (!SameOrigin(ctx.Request))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (_clients.Count >= MaxClients)
        {
            ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        using var ws = await ctx.WebSockets.AcceptWebSocketAsync().ConfigureAwait(false);
        int id = Interlocked.Increment(ref _nextId);
        var slot = new ClientSlot();
        _clients[id] = slot;

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted);
        var ct = linked.Token;
        try
        {
            var sendTask = SendLoopAsync(ws, slot, SendTimeout, ct);
            var recvTask = RecvLoopAsync(ws, slot, ct);
            await Task.WhenAny(sendTask, recvTask).ConfigureAwait(false);
            linked.Cancel();
            try { await Task.WhenAll(sendTask, recvTask).ConfigureAwait(false); } catch { }
            if (ws.State == WebSocketState.CloseReceived)
                try { await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).ConfigureAwait(false); } catch { }
        }
        finally
        {
            _clients.TryRemove(id, out _);
            slot.Dispose();
        }
    }

    // A browser's Sec-Fetch-Site decides when present: a page cannot set it, and it stays right behind a
    // reverse proxy that is not a trusted proxy. Otherwise no Origin means not a browser page, and a
    // browser's Origin must match scheme, host, and port (after ForwardedHeadersMiddleware has applied
    // any trusted reverse-proxy headers).
    internal static bool SameOrigin(HttpRequest r)
    {
        string sfs = r.Headers["Sec-Fetch-Site"].ToString();
        if (sfs.Length > 0)
            return string.Equals(sfs, "same-origin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(sfs, "none", StringComparison.OrdinalIgnoreCase);
        string? origin = r.Headers.Origin;
        if (string.IsNullOrEmpty(origin)) return true;
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var u)) return false;
        if (!string.Equals(u.Scheme, r.Scheme, StringComparison.OrdinalIgnoreCase)) return false;
        if (!string.Equals(u.Host, r.Host.Host, StringComparison.OrdinalIgnoreCase)) return false;
        int reqPort = r.Host.Port ?? (string.Equals(r.Scheme, "https", StringComparison.OrdinalIgnoreCase) ? 443 : 80);
        return u.Port == reqPort;
    }

    private static async Task RecvLoopAsync(WebSocket ws, ClientSlot slot, CancellationToken ct)
    {
        var buf = new byte[64];
        try
        {
            while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
            {
                var res = await ws.ReceiveAsync(buf, ct).ConfigureAwait(false);
                if (res.MessageType == WebSocketMessageType.Close) break;
                if (res.MessageType == WebSocketMessageType.Text)
                {
                    string s = Encoding.UTF8.GetString(buf, 0, res.Count);
                    int mask = 0;
                    if (s.Contains('A')) mask |= 1;
                    if (s.Contains('B')) mask |= 2;
                    slot.SetMask(mask);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
    }

    private static async Task SendLoopAsync(WebSocket ws, ClientSlot slot, TimeSpan sendTimeout, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
            {
                await slot.WaitAsync(ct).ConfigureAwait(false);
                for (int idx = 0; idx < 2; idx++)
                {
                    var frame = slot.Take(idx);
                    if (frame is null) continue;
                    try
                    {
                        using var send = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        send.CancelAfter(sendTimeout);
                        await ws.SendAsync(
                            frame.Buffer.AsMemory(0, frame.Length),
                            WebSocketMessageType.Binary,
                            endOfMessage: true,
                            send.Token).ConfigureAwait(false);
                    }
                    finally
                    {
                        frame.Release();
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
    }

    internal sealed class PooledFrame
    {
        public readonly byte[] Buffer;
        public readonly int Length;
        private int _refs;

        public PooledFrame(byte[] buffer, int length, int initialRefs)
        {
            Buffer = buffer;
            Length = length;
            _refs = initialRefs;
        }

        public void Release()
        {
            if (Interlocked.Decrement(ref _refs) == 0)
                ArrayPool<byte>.Shared.Return(Buffer);
        }
    }

    private sealed class ClientSlot : IDisposable
    {
        public volatile int Mask;
        private PooledFrame? _latestA;
        private PooledFrame? _latestB;
        private readonly SemaphoreSlim _signal = new(0, 1);
        private int _disposed;

        public void SetMask(int mask)
        {
            Mask = mask;
            if ((mask & 1) == 0) Interlocked.Exchange(ref _latestA, null)?.Release();
            if ((mask & 2) == 0) Interlocked.Exchange(ref _latestB, null)?.Release();
        }

        public void Enqueue(int idx, PooledFrame frame)
        {
            if (Volatile.Read(ref _disposed) != 0) { frame.Release(); return; }
            var prev = idx == 1
                ? Interlocked.Exchange(ref _latestB, frame)
                : Interlocked.Exchange(ref _latestA, frame);
            prev?.Release();
            // Dispose may have run between the check above and the exchange.
            if (Volatile.Read(ref _disposed) != 0)
            {
                (idx == 1 ? Interlocked.Exchange(ref _latestB, null) : Interlocked.Exchange(ref _latestA, null))?.Release();
                return;
            }
            if (_signal.CurrentCount == 0)
            {
                try { _signal.Release(); }
                catch (SemaphoreFullException) { }
                catch (ObjectDisposedException) { }
            }
        }

        public PooledFrame? Take(int idx) =>
            idx == 1
                ? Interlocked.Exchange(ref _latestB, null)
                : Interlocked.Exchange(ref _latestA, null);

        public Task WaitAsync(CancellationToken ct) => _signal.WaitAsync(ct);

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            Interlocked.Exchange(ref _latestA, null)?.Release();
            Interlocked.Exchange(ref _latestB, null)?.Release();
            _signal.Dispose();
        }
    }
}
