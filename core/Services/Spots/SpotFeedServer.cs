using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RadioWebControl.Core.Services.Spots
{
    /// <summary>
    /// A tiny DX cluster on this PC, for a logger's telnet window: N1MM
    /// Logger+ connects to it the way it connects to CW Skimmer, and every
    /// spot published here lands in the logger's band map. There, a click
    /// puts the call in the logger's entry field with its call history.
    ///
    /// It only ever sends spot lines and a prompt; whatever the logger sends
    /// back (its callsign, set/ commands) is answered with the prompt and
    /// otherwise ignored. Nothing here touches a radio.
    /// </summary>
    public sealed class SpotFeedServer : IDisposable
    {
        /// <summary>Spots younger than this are sent to a logger when it connects.</summary>
        public static readonly TimeSpan ReplayWindow = TimeSpan.FromMinutes(10);
        private const int ReplayMax = 100;
        private static readonly TimeSpan LoginWait = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan WriteWait = TimeSpan.FromSeconds(5);

        private readonly string _appName;
        private readonly Action<string> _log;
        private readonly object _lock = new();
        private readonly List<Client> _clients = new();
        private readonly LinkedList<(DateTime At, string Line)> _recent = new();
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;

        /// <param name="log">Where connect, disconnect and listen messages go (the app's logger).</param>
        public SpotFeedServer(string appName, Action<string>? log = null)
        {
            _appName = appName;
            _log = log ?? (_ => { });
        }

        public bool Listening { get { lock (_lock) return _listener is not null; } }
        public int Port { get; private set; }
        public int Clients { get { lock (_lock) return _clients.Count(c => c.LoggedIn); } }

        /// <summary>Listens on the port, on this PC only unless allowNetwork. Throws if the port is taken.</summary>
        public void Start(int port, bool allowNetwork)
        {
            Stop();
            var listener = new TcpListener(allowNetwork ? IPAddress.Any : IPAddress.Loopback, port);
            listener.Start();
            var cts = new CancellationTokenSource();
            lock (_lock)
            {
                _listener = listener;
                _cts = cts;
            }
            Port = port;
            _ = AcceptLoopAsync(listener, cts.Token);
            _log($"Listening on port {port} ({(allowNetwork ? "network" : "this PC only")})");
        }

        public void Stop()
        {
            TcpListener? listener;
            CancellationTokenSource? cts;
            Client[] clients;
            lock (_lock)
            {
                listener = _listener;
                cts = _cts;
                clients = _clients.ToArray();
                _listener = null;
                _cts = null;
                _clients.Clear();
            }
            if (listener is null) return;
            cts?.Cancel();
            try { listener.Stop(); } catch { }
            foreach (var c in clients) c.Close();
            Port = 0;
            _log("Stopped");
        }

        /// <summary>Sends a spot line to every connected logger, and keeps it for loggers that connect later.</summary>
        public void Publish(string line)
        {
            Client[] clients;
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                _recent.AddLast((now, line));
                while (_recent.Count > ReplayMax || _recent.First is { } f && now - f.Value.At > ReplayWindow)
                    _recent.RemoveFirst();
                clients = _clients.Where(c => c.LoggedIn).ToArray();
            }
            foreach (var c in clients) _ = SendAsync(c, line + "\r\n");
        }

        private string[] RecentLines()
        {
            lock (_lock)
            {
                var cutoff = DateTime.UtcNow - ReplayWindow;
                return _recent.Where(r => r.At >= cutoff).Select(r => r.Line).ToArray();
            }
        }

        private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient tcp;
                try { tcp = await listener.AcceptTcpClientAsync(ct); }
                catch { break; }
                _ = HandleClientAsync(tcp, ct);
            }
        }

        private async Task HandleClientAsync(TcpClient tcp, CancellationToken ct)
        {
            var client = new Client(tcp);
            lock (_lock) _clients.Add(client);
            var who = tcp.Client.RemoteEndPoint?.ToString() ?? "?";
            try
            {
                tcp.NoDelay = true;
                var reader = new StreamReader(tcp.GetStream(), Encoding.Latin1);
                await SendAsync(client, $"\r\nWelcome to the {_appName} spot feed.\r\nPlease enter your call: ");

                using (var wait = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    wait.CancelAfter(LoginWait);
                    string? first = null;
                    try { first = await reader.ReadLineAsync(wait.Token); }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
                    var call = Printable(first);
                    client.Call = call.Length is > 0 and <= 15 ? call.ToUpperInvariant() : "LOGGER";
                }

                var prompt = $"{client.Call} de {_appName} >\r\n";
                var hello = new StringBuilder($"Hello {client.Call}. Spots from {_appName} follow.\r\n");
                foreach (var line in RecentLines()) hello.Append(line).Append("\r\n");
                hello.Append(prompt);
                await SendAsync(client, hello.ToString());
                client.LoggedIn = true;
                _log($"{client.Call} connected from {who}");

                while (!ct.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync(ct);
                    if (line is null) break;
                    var text = Printable(line);
                    if (text.Length == 0) continue;
                    if (text.Equals("bye", StringComparison.OrdinalIgnoreCase) || text.Equals("quit", StringComparison.OrdinalIgnoreCase))
                        break;
                    await SendAsync(client, prompt);
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
            {
            }
            finally
            {
                lock (_lock) _clients.Remove(client);
                client.Close();
                if (client.LoggedIn) _log($"{client.Call} disconnected");
            }
        }

        private static async Task SendAsync(Client client, string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            if (!await client.WriteLock.WaitAsync(WriteWait)) return;
            try
            {
                using var cts = new CancellationTokenSource(WriteWait);
                await client.Tcp.GetStream().WriteAsync(bytes, cts.Token);
            }
            catch
            {
                client.Close();
            }
            finally
            {
                client.WriteLock.Release();
            }
        }

        // Telnet option bytes and control characters dropped.
        private static string Printable(string? s) =>
            new string((s ?? "").Where(c => c >= ' ' && c < 127).ToArray()).Trim();

        public void Dispose() => Stop();

        private sealed class Client
        {
            public Client(TcpClient tcp) => Tcp = tcp;
            public TcpClient Tcp { get; }
            public SemaphoreSlim WriteLock { get; } = new(1, 1);
            public string Call { get; set; } = "";
            public volatile bool LoggedIn;
            public void Close() { try { Tcp.Close(); } catch { } }
        }
    }
}
