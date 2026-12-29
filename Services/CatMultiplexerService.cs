using System.Collections.Concurrent;
using System.IO.Ports;
using RadioWebControl.Core.Services;
using System.Text;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Central CAT multiplexer that owns the serial port and services multiple clients
    /// </summary>
    public class CatMultiplexerService : IDisposable
    {
        private ICatTransport? _link;
        private readonly SemaphoreSlim _serialSemaphore = new(1, 1);
        private readonly ILogger<CatMultiplexerService> _logger;
        private readonly ConcurrentQueue<CatRequest> _commandQueue = new();
        // Recreated on every reconnect (see CloseSerialPortAsync) — a single
        // CancellationTokenSource can only be cancelled once, so reusing the
        // same instance across a disconnect/reconnect cycle would leave
        // ProcessCommandQueueAsync permanently cancelled after the first
        // disconnect.
        private CancellationTokenSource _cancellationTokenSource = new();
        private Task? _processingTask;

        // Auto-Information support
        private readonly CatMessageBuffer _messageBuffer;
        private readonly CatMessageDispatcher _messageDispatcher;
        private readonly RadioStateService _radioStateService;
        private bool _autoInformationEnabled = false;

        private readonly PendingReplies _pendingResponses = new();
        private TaskCompletionSource<bool>? _initializationCompletionSource;

        // Debounced post-VS re-query for single-receiver radios (cancel-and-
        // restart on rapid A/B flips).
        private CancellationTokenSource? _vsRequeryCts;
        private const int VsRequerySettleMs = 500;

        public bool IsConnected => _link?.IsOpen ?? false;

        /// <summary>
        /// Asked before anything that keys the radio: why it may not transmit, or
        /// null. Set at start-up (Program.cs), and enforced on every command by
        /// <see cref="TransmitGateTransport"/>.
        /// </summary>
        public Func<string?>? TransmitCheck { get; set; }

        /// <summary>Why the radio may not transmit now, or null.</summary>
        public string? TransmitRefusal => TransmitCheck?.Invoke();

        private ICatTransport Gated(ICatTransport link) => new TransmitGateTransport(link, () => TransmitRefusal, _logger,
            keying: () => Interlocked.Increment(ref _keyUps));

        // Commands sent that key the radio, whoever sent them.
        private long _keyUps;

        /// <summary>
        /// Transmit off for a program that has gone or held transmit too long,
        /// sent until the radio confirms it (<see cref="TransmitRelease"/>).
        /// </summary>
        public Task<bool> ReleaseTransmitAsync(string who, CancellationToken stopping)
        {
            var before = Interlocked.Read(ref _keyUps);
            return TransmitRelease.UntilReceivingAsync(
                () => SendCommandAsync("TX0;", who),
                () => SendCommandAsync("TX;", who),
                () => Interlocked.Read(ref _keyUps) != before,
                tx2IsOperator: !RadioCapabilities.UsesFiveByteCat(_radioStateService.RadioModel),
                who, _logger, stopping);
        }

        /// <summary>Why the last ConnectAsync didn't open the port; None after a good one (#460).</summary>
        public ConnectFailure LastConnectFailure { get; private set; }

        // For tests: a scripted link in place of the port (see ConnectAsync).
        internal void AttachTransport(ICatTransport link)
        {
            _link = Gated(link);
            _link.DataReceived += data => _messageBuffer.AppendData(data);
            _link.Open();
        }

        /// <summary>
        /// Raises RTS only, for a radio that won't answer CAT with it low. The
        /// port opens with DTR and RTS low; see SerialCatTransport. True when
        /// RTS went up just now.
        /// </summary>
        public bool RaiseRtsForCat()
        {
            var link = _link;
            if (link == null || !link.RaiseRts()) return false;
            _logger.LogWarning("CAT: no answer with RTS low, so RTS is now raised on {PortName} (DTR stays low)", link.PortName);
            return true;
        }

        /// <summary>
        /// Puts RTS back low when raising it didn't make the radio answer (it's
        /// probably off). Otherwise RTS would stay up until YWC closes, and a
        /// radio switched on later with PC KEYING on RTS could transmit.
        /// </summary>
        public void LowerRtsForCat()
        {
            var link = _link;
            if (link == null) return;
            link.LowerRts();
            _logger.LogInformation("CAT: still no answer with RTS raised, so RTS is low again on {PortName}", link.PortName);
        }

        public CatMultiplexerService(
            ILogger<CatMultiplexerService> logger,
            CatMessageBuffer messageBuffer,
            CatMessageDispatcher messageDispatcher,
            RadioStateService radioStateService)
        {
            _logger = logger;
            _messageBuffer = messageBuffer;
            _messageDispatcher = messageDispatcher;
            _radioStateService = radioStateService;

            _messageBuffer.MessageReceived += OnMessageReceived;
            _messageDispatcher.OnInitializationComplete = SignalInitializationComplete;

            ChangeWatch = new RadioChangeWatch(logger);
            _radioStateService.PropertyChanged += OnRadioStateChanged;
            _messageDispatcher.OnActiveVfoChanged = SchedulePostVsRequery;
        }

        /// <summary>Logs transmit and split changes YWC didn't cause, and replies it didn't ask for.</summary>
        public RadioChangeWatch ChangeWatch { get; }

        private void OnRadioStateChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            // Changes during connect are YWC reading the radio, not changes.
            if (!_radioStateService.IsInitialized || _link?.IsOpen != true) return;
            switch (e.PropertyName)
            {
                case nameof(RadioStateService.IsTransmitting):
                    ChangeWatch.OnTransmitChanged(_radioStateService.IsTransmitting);
                    break;
                case nameof(RadioStateService.SplitMode):
                    ChangeWatch.OnSplitChanged(_radioStateService.SplitMode);
                    break;
                case nameof(RadioStateService.TxVfo):
                    ChangeWatch.OnTxVfoChanged(_radioStateService.TxVfo);
                    break;
            }
        }

        private void SchedulePostVsRequery()
        {
            if (!_radioStateService.IsSingleReceiver || !_radioStateService.IsInitialized)
                return;

            _vsRequeryCts?.Cancel();
            _vsRequeryCts?.Dispose();
            _vsRequeryCts = new CancellationTokenSource();
            var token = _vsRequeryCts.Token;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(VsRequerySettleMs, token);
                    _logger.LogDebug(
                        "Post-VS re-query: reading active VFO {Vfo} receive controls after A/B switch",
                        _radioStateService.ActiveVfo == 0 ? "A" : "B");
                    foreach (var q in CatCommands.ForModel(CatCommands.SingleReceiverPerVfoQueries, _radioStateService.RadioModel))
                        await SendCommandAndDispatchAsync(q, "VsRequery", token);
                }
                catch (OperationCanceledException)
                {
                    // Rapid A/B flip — a newer re-query superseded this one.
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Post-VS per-VFO re-query failed");
                }
            }, token);
        }

        private void OnMessageReceived(object? sender, CatMessageReceivedEventArgs e)
        {
            var message = e.Message.Trim();

            // Suppress high-frequency RM meter poll responses from logs
            if (!message.StartsWith("RM"))
            {
                // Debug: the S-meter alone lands here ~10 times a second. This was
                // the single largest contributor to a 12 MB/day log file.
                _logger.LogDebug("[CatMultiplexerService] OnMessageReceived: {Message}", message);
            }

            if (message.Length < 2) return;

            var prefix = ReplyKey(message);

            // DT messages always go to the dispatcher — never to _pendingResponses.
            // This is the only path that triggers SignalInitializationComplete.
            if (prefix == "DT")
            {
                _logger.LogDebug("[CatMultiplexerService] >>> Dispatching DT message: {Message}", message);
                _messageDispatcher.DispatchMessage(message);
                return; // Do not fall through to _pendingResponses
            }

            // The radio's "?;" says it refused a command but not which one.
            // SendSetAsync watches this count (see there).
            if (message == "?;")
            {
                // A memory scan's read of an empty channel is answered "?;"
                // (see SendReadOrRefusalAsync): hand it to that read.
                var refusalKey = Volatile.Read(ref _refusalReadKey);
                if (refusalKey != null && _pendingResponses.TryAnswer(refusalKey, "?"))
                    return;

                // A refusal comes alone. A "?;" after other unsolicited
                // messages is part of the radio's own burst: the FT-991A
                // answers MD03; with "... MD03; ?; NA01; ..." and applies it
                // (bench, 2026-12-06).
                if (Interlocked.Read(ref _unsolicitedCount) == Interlocked.Read(ref _unsolicitedAtWrite))
                    Interlocked.Increment(ref _rejectCount);
                return; // nothing for the dispatcher or a waiting read
            }

            if (!_pendingResponses.TryAnswer(prefix, message.TrimEnd(';')))
            {
                if (prefix != "RM")
                {
                    Interlocked.Increment(ref _unsolicitedCount);
                    ChangeWatch.NoteUnasked(message);
                }
                _messageDispatcher.DispatchMessage(message);
            }
        }

        public Task<bool> ConnectAsync(string portName, int baudRate = 38400) => ConnectAsync(portName, baudRate, quiet: false);

        /// <param name="quiet">Background retries (#460): failures go to Debug, not Error,
        /// so a port that stays busy doesn't fill the log.</param>
        public async Task<bool> ConnectAsync(string portName, int baudRate, bool quiet)
        {
            if (!await _serialSemaphore.WaitAsync(5000))
            {
                _logger.LogError("ConnectAsync: timed out waiting for serial semaphore — possible deadlock");
                LastConnectFailure = ConnectFailure.Other;
                return false;
            }
            try
            {
                LastConnectFailure = ConnectFailure.None;
                if (_link?.IsOpen == true)
                {
                    if (string.Equals(_link.PortName, portName, StringComparison.OrdinalIgnoreCase)
                        && _link.BaudRate == baudRate)
                    {
                        _logger.LogInformation("Port {PortName} already connected", portName);
                        return true;
                    }

                    // Settings changed the port/baud rate while a connection was
                    // already open (e.g. Settings page save). Previously this
                    // branch just returned true without ever opening the new
                    // port, silently ignoring the change (#65 follow-up,
                    // reported by iu1teu). Close the old port first so the new
                    // one actually gets opened below.
                    _logger.LogInformation(
                        "Serial settings changed ({OldPort}@{OldBaud} → {NewPort}@{NewBaud}) — reconnecting",
                        _link.PortName, _link.BaudRate, portName, baudRate);
                    await CloseSerialPortAsync();
                }

                var model = _radioStateService.RadioModel;
                if (RadioCapabilities.UsesFiveByteCat(model))
                {
                    // The FT-847 and the FT-817/818/857/897 speak the older binary
                    // CAT, so a translator sits between the port and the text CAT
                    // everything here uses.
                    IFt847Port ft847Port;
                    if (StubRadio.Enabled)
                    {
                        ft847Port = new Ft847Simulator(portName, baudRate, model);
                        _logger.LogWarning("STUB RADIO: {Variable}=1, so CAT goes to a simulated {Model}, not {PortName}",
                            StubRadio.EnvironmentVariable, model, portName);
                    }
                    else
                    {
                        var ports = SerialPort.GetPortNames();
                        if (!SerialPortPaths.IsPresent(portName, ports))
                        {
                            if (quiet) _logger.LogDebug("Port {PortName} not found", portName);
                            else _logger.LogError("Port {PortName} not found", portName);
                            LastConnectFailure = ConnectFailure.PortMissing;
                            return false;
                        }
                        ft847Port = new SerialFt847Port(portName, baudRate);
                    }
                    _link = new Ft847CatTransport(ft847Port, _logger, model: model);
                }
                else if (StubRadio.Enabled)
                {
                    // No COM port is opened at all, so the configured one may
                    // be missing or belong to another program.
                    _link = new StubRadio(_radioStateService.RadioModel, portName, baudRate);
                    _logger.LogWarning("STUB RADIO: {Variable}=1, so CAT goes to a simulated {Model}, not {PortName}",
                        StubRadio.EnvironmentVariable, _radioStateService.RadioModel, portName);
                }
                else
                {
                    var availablePorts = SerialPort.GetPortNames();
                    if (!quiet) _logger.LogInformation("Available COM ports: {Ports}", string.Join(", ", availablePorts));

                    if (!SerialPortPaths.IsPresent(portName, availablePorts))
                    {
                        if (quiet) _logger.LogDebug("Port {PortName} not found", portName);
                        else _logger.LogError("Port {PortName} not found", portName);
                        LastConnectFailure = ConnectFailure.PortMissing;
                        return false;
                    }

                    _link = new SerialCatTransport(portName, baudRate);
                }

                // The FTX-1's CAT differs enough to need translating - see Ftx1Cat.
                if (RadioCapabilities.IsFtx1(model))
                    _link = new Ftx1CatTransport(_link, _logger);

                // Outermost, so nothing that keys the radio gets round it.
                _link = Gated(_link);

                _link.DataReceived += data => _messageBuffer.AppendData(data);
                _link.Open();
                await Task.Delay(50);

                _logger.LogInformation("✓ Connected to {PortName} at {BaudRate} baud, 8-N-2", portName, baudRate);

                // Start processing queue
                _processingTask = Task.Run(() => ProcessCommandQueueAsync(_cancellationTokenSource.Token));

                return true;
            }
            catch (Exception ex)
            {
                LastConnectFailure = ConnectFailureText.Classify(ex);
                if (quiet) _logger.LogDebug("Failed to connect to {PortName}: {Message}", portName, ex.Message);
                else _logger.LogError(ex, "Failed to connect to {PortName}", portName);
                // The port never opened: drop the half-made link so the next
                // try starts clean and nothing listens on a dead handler.
                var dead = _link;
                _link = null;
                try { dead?.Dispose(); } catch { /* it never opened */ }
                return false;
            }
            finally
            {
                _serialSemaphore.Release();
            }
        }

        /// <summary>
        /// Enable Auto Information mode - radio sends updates automatically
        /// </summary>
        public async Task EnableAutoInformationAsync()
        {
            await SendCommandAsync("AI1;", "System");
            await SendCommandAsync("DT0;", "System");
        }

        /// <summary>
        /// Disable Auto Information mode
        /// </summary>
        public async Task DisableAutoInformationAsync()
        {
            await SendCommandAsync("AI0;", "System");
        }

        /// <summary>
        /// Query all initial radio parameters to populate state
        /// </summary>
        private async Task QueryInitialStateAsync()
        {
            _logger.LogInformation("Querying initial radio state...");

            var commands = new[]
            {
                "FA;",    // VFO A frequency
                "FB;",    // VFO B frequency
                "MD0;",   // VFO A mode
                "MD1;",   // VFO B mode
                "SM0;",   // VFO A S-meter
                "SM1;",   // VFO B S-meter
                "PC;",    // Power
                "AN0;",   // VFO A antenna
                "AN1;",   // VFO B antenna
                "TX;",    // TX status
            };

            foreach (var cmd in commands)
            {
                try
                {
                    var response = await SendCommandAsync(cmd, "InitialQuery");
                    if (!string.IsNullOrEmpty(response))
                    {
                        _messageDispatcher.DispatchMessage(response + ";");
                    }
                    await Task.Delay(10);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to query {Command}", cmd);
                }
            }

            _logger.LogInformation("✓ Initial state queried");
        }

        // Read-query helper: send a command, await its response, AND forward the
        // response through CatMessageDispatcher so it updates RadioStateService.
        //
        // Plain SendCommandAsync resolves the response via _pendingResponses and
        // returns it to the awaiter without dispatching — fine for callers that
        // parse the response themselves, but wrong for "read this property into
        // app state" queries. Without this helper the readQueries loop in
        // RadioInitializationService silently failed for every property it
        // queried (PC, MG, PR, PL, GT0/1, PA0/1, ...). Reported by SP3L-Jacek
        // as #35: YWC's slider stayed at the persisted Power instead of
        // reflecting the radio's actual setting on startup.
        public async Task SendCommandAndDispatchAsync(string command, string clientId, CancellationToken cancellationToken = default)
        {
            var response = await SendCommandAsync(command, clientId, cancellationToken);
            if (!string.IsNullOrEmpty(response))
            {
                _messageDispatcher.DispatchMessage(response + ";");
            }
        }

        // A set command: written, and nothing waits for a reply. SendCommandAsync
        // waits up to its timeout for an answer a set never gives, so a list of
        // them took 150 ms each (Bruce VK2RT, #250: a band change with his RTTY
        // setup was slow beside FLrig). It also took over the reply slot of any
        // read with the same two letters while it waited. A reply that does come,
        // such as the radio's "?;", goes to the dispatcher like any unasked one.
        // SendToSerialPortAsync still leaves 15 ms after each write.
        public Task SendWithoutReplyAsync(string command, CancellationToken cancellationToken = default)
        {
            if (_link?.IsOpen != true)
                return Task.CompletedTask;
            _pendingResponses.NoteSet();
            return SendToSerialPortAsync(command, cancellationToken);
        }

        // A set command whose refusal is reported: the radio answers a refused
        // command with "?;" (FT-991A, 6-26 ms after the write; accepted sets
        // give no direct reply), so a "?;" counted during the write and the
        // observation window, with no unsolicited message before it, is taken
        // as this set's refusal (see OnMessageReceived). One checked set
        // at a time, so two of them cannot blame each other. shortcut: a "?;"
        // caused by an unrelated read in the same window is also blamed on
        // the set; the meter and state reads YWC sends are all supported
        // commands. Radios that never say "?;" show every set as accepted.
        public const int SetObservationMs = 45;
        private long _rejectCount;
        private long _unsolicitedCount;     // messages no read was waiting for, RM meter pushes excluded
        private long _unsolicitedAtWrite;   // _unsolicitedCount when the last checked set was written
        private readonly SemaphoreSlim _checkedSetGate = new(1, 1);

        public async Task SendSetAsync(string command, CancellationToken cancellationToken = default)
        {
            if (_link?.IsOpen != true)
                return;
            await _checkedSetGate.WaitAsync(cancellationToken);
            try
            {
                var before = Interlocked.Read(ref _rejectCount);
                _pendingResponses.NoteSet();
                Interlocked.Exchange(ref _unsolicitedAtWrite, Interlocked.Read(ref _unsolicitedCount));
                await SendToSerialPortAsync(command, cancellationToken);
                await Task.Delay(SetObservationMs, cancellationToken);
                if (Interlocked.Read(ref _rejectCount) != before)
                {
                    _logger.LogWarning("The radio refused {Command} (answered \"?;\")", command.Trim());
                    throw new CatRejectedException(command.Trim());
                }
            }
            finally
            {
                _checkedSetGate.Release();
            }
        }

        // The key that pairs a reply with the read waiting for it. Most commands
        // are keyed on their two letters, but the meter reads share theirs: RM0,
        // RM5 and RM7 all start "RM", SM0 and SM1 both start "SM". Keyed on two
        // letters, a reply that arrived after its own read had timed out was
        // handed to the next read with the same letters, so the power gauge
        // showed an RM0 value (bench, FTdx101MP, MS21 pinned, 2026-10-07).
        public static string ReplyKey(string text)
        {
            if (text.Length >= 3
                && (text.StartsWith("RM", StringComparison.Ordinal) || text.StartsWith("SM", StringComparison.Ordinal))
                && char.IsDigit(text[2]))
            {
                return text.Substring(0, 3);
            }
            return text.Substring(0, 2);
        }

        // A read the radio may refuse, such as MR{ch}; for an empty memory
        // channel. SendCommandAsync ignores the radio's "?;", so each empty
        // channel waited out its whole timeout: reading 99 channels with 3 in
        // use took about 50 s (FTdx101MP, 2026-12-21). Here a "?;" ends the
        // read at once and comes back as "?". One such read at a time, so a
        // "?;" can only be meant for it; one from an unrelated read in the
        // same moment would also end it, so a caller that is about to
        // overwrite a channel it took for empty checks it again first.
        private string? _refusalReadKey;
        private readonly SemaphoreSlim _refusalReadGate = new(1, 1);

        public async Task<string?> SendReadOrRefusalAsync(string command, CancellationToken cancellationToken, int timeoutMs)
        {
            if (_link?.IsOpen != true)
                return null;
            await _refusalReadGate.WaitAsync(cancellationToken);
            try
            {
                var key = ReplyKey(command);
                Volatile.Write(ref _refusalReadKey, key);
                return await _pendingResponses.AskAsync(key, command.EndsWith(";") ? command : command + ";",
                    () => SendToSerialPortAsync(command, cancellationToken), timeoutMs, cancellationToken);
            }
            finally
            {
                Volatile.Write(ref _refusalReadKey, null);
                _refusalReadGate.Release();
            }
        }

        // A plain read already waiting for its answer isn't sent again; the
        // caller shares that answer (see PendingReplies).
        public async Task<string?> SendCommandAsync(string command, string clientId, CancellationToken cancellationToken = default, int timeoutMs = 150)
        {
            if (_link?.IsOpen != true)
                return null;

            return await _pendingResponses.AskAsync(ReplyKey(command), command.EndsWith(";") ? command : command + ";",
                () => SendToSerialPortAsync(command, cancellationToken), timeoutMs, cancellationToken);
        }

        // As SendCommandAsync, and the answer also updates YWC's own state.
        // For N1MM's reads: an answer N1MM takes, such as FA after a tune, is
        // one the dispatcher would otherwise never see.
        public async Task<string?> SendReadAndDispatchAsync(string command, string clientId, CancellationToken cancellationToken, int timeoutMs)
        {
            var response = await SendCommandAsync(command, clientId, cancellationToken, timeoutMs);
            if (!string.IsNullOrEmpty(response))
                _messageDispatcher.DispatchMessage(response + ";");
            return response;
        }

        private async Task ProcessCommandQueueAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Command queue processor started");

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    if (_commandQueue.TryDequeue(out var request))
                    {
                        await ProcessSingleCommandAsync(request);
                    }
                    else
                    {
                        await Task.Delay(2, cancellationToken);
                    }
                }
                catch (TaskCanceledException tce)
                {
                    _logger.LogInformation("Command queue processor canceled: {Message}", tce.Message);
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing command queue");
                    await Task.Delay(20, cancellationToken);
                }
            }

            _logger.LogInformation("Command queue processor stopped");
        }

        private async Task ProcessSingleCommandAsync(CatRequest request)
        {
            try
            {
                if (_link?.IsOpen != true)
                {
                    _logger.LogError("[{ClientId}] Command #{RequestId} failed: Serial port not open", request.ClientId, request.RequestId);
                    request.CompletionSource.SetResult(string.Empty);
                    return;
                }

                // Drain any bytes that arrived before this command was issued,
                // routing them through the normal message pipeline instead of
                // discarding them. This used to call DiscardInBuffer() here,
                // which silently ate unsolicited FA/FB auto-info pushes that
                // happened to land in the OS receive buffer just before the
                // next queued command started — the only way YWC ever learns
                // about a frequency change, since nothing polls for FA/FB.
                // On real hardware DataReceived usually wins that race, but
                // over a slower virtual serial port (e.g. VSPE) it doesn't,
                // reported by iu1teu on #74 as FTDX3000 frequency updates
                // never arriving over a VSPE-routed connection.
                if (_link.BytesToRead > 0)
                {
                    var pending = _link.ReadExisting();
                    _messageBuffer.AppendData(pending);
                }

                var fullCommand = request.Command.EndsWith(";") ? request.Command : request.Command + ";";
                fullCommand = NormalizeFrequencyWidth(fullCommand);
                var commandBytes = Encoding.ASCII.GetBytes(fullCommand);

                _logger.LogDebug("[{ClientId}] >>> #{RequestId}: {Command}", request.ClientId, request.RequestId, fullCommand.TrimEnd(';'));

                ChangeWatch.NoteSent(fullCommand);
                _link.Write(commandBytes, 0, commandBytes.Length);

                _logger.LogDebug("[{ClientId}] <<< #{RequestId}: (response will be handled asynchronously)", request.ClientId, request.RequestId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{ClientId}] Error processing command #{RequestId}: '{Command}'",
                    request.ClientId, request.RequestId, request.Command);
                request.CompletionSource.SetException(ex);
            }
        }

        // The FTDX3000 uses 8-digit FA/FB frequency values; every other supported
        // radio uses 9. YWC formats writes as 9 digits everywhere, so on an 8-digit
        // radio a frequency SET (FA/FB with a value) is malformed and silently
        // ignored — iu1teu #78: FTDX3000 frequency changes from the UI, and +5k,
        // never reached the radio. We reformat FA/FB SET commands to the width the
        // radio actually reported at connect (RadioStateService.FrequencyDigits,
        // learned from its FA/FB responses). No-op for 9-digit radios (the default),
        // for query forms (FA;/FB;), and for any non-FA/FB command.
        private string NormalizeFrequencyWidth(string command)
        {
            int digits = _radioStateService.FrequencyDigits;
            if (digits == 9 || command.Length < 4) return command;                  // default width or too short (e.g. "FA;")
            if (!command.StartsWith("FA") && !command.StartsWith("FB")) return command;

            var body = command.EndsWith(";") ? command[2..^1] : command[2..];
            if (body.Length == 0 || body.Length == digits) return command;          // query form, or already correct width
            if (!long.TryParse(body, out var hz)) return command;                    // not a plain frequency value

            return command[..2] + hz.ToString("D" + digits) + ";";
        }

        public async Task DisconnectAsync()
        {
            bool acquired = await _serialSemaphore.WaitAsync(5000);
            if (!acquired)
                _logger.LogWarning("DisconnectAsync: timed out waiting for serial semaphore — forcing disconnect without lock");
            try
            {
                await CloseSerialPortAsync();
            }
            finally
            {
                if (acquired) _serialSemaphore.Release();
            }
        }

        // Shared by DisconnectAsync (acquires _serialSemaphore itself) and
        // ConnectAsync's reconnect path (already holds the semaphore) — must
        // NOT acquire _serialSemaphore itself, or ConnectAsync would deadlock.
        private async Task CloseSerialPortAsync()
        {
            _cancellationTokenSource.Cancel();

            if (_processingTask != null)
            {
                await _processingTask;
            }

            if (_link?.IsOpen == true)
            {
                if (_autoInformationEnabled)
                {
                    try
                    {
                        var cmdBytes = Encoding.ASCII.GetBytes("AI0;");
                        _link.Write(cmdBytes, 0, cmdBytes.Length);
                        await Task.Delay(100);
                    }
                    catch { /* Ignore errors during disconnect */ }
                }

                _link.Close();
                _logger.LogInformation("Disconnected from serial port");
            }

            _link?.Dispose();
            _link = null;
            _autoInformationEnabled = false;

            // Recreate so the next ConnectAsync's command-queue processor
            // gets a fresh, non-cancelled token.
            _cancellationTokenSource.Dispose();
            _cancellationTokenSource = new CancellationTokenSource();

            _vsRequeryCts?.Cancel();
            _vsRequeryCts?.Dispose();
            _vsRequeryCts = null;
        }

        public void Dispose()
        {
            _vsRequeryCts?.Cancel();
            _vsRequeryCts?.Dispose();
            DisconnectAsync().GetAwaiter().GetResult();
            _serialSemaphore?.Dispose();
            _cancellationTokenSource?.Dispose();
        }

        private class CatRequest
        {
            public int RequestId { get; set; }
            public string ClientId { get; set; } = string.Empty;
            public string Command { get; set; } = string.Empty;
            public TaskCompletionSource<string> CompletionSource { get; set; } = null!;
            public DateTime Timestamp { get; set; }
        }

        /// <summary>
        /// Send initialization commands quickly without waiting for individual responses.
        /// Responses are handled asynchronously via Auto Information mode.
        /// </summary>
        // Diagnostic for issue #73: log the thread pool's available-thread
        // headroom. When the pool is starved (all threads blocked, replacements
        // injected at only ~1/sec), available worker threads sit at or near 0
        // and every await continuation — including this init burst's Task.Delay
        // — stalls ~1s each, dilating startup to ~1 Hz and hanging init. If the
        // async-logging + min-threads fixes work, these numbers stay healthy.
        private void LogThreadPoolState(string phase)
        {
            ThreadPool.GetAvailableThreads(out int availWorker, out int availIo);
            ThreadPool.GetMaxThreads(out int maxWorker, out int maxIo);
            _logger.LogInformation(
                "[ThreadPoolDiag] {Phase}: worker avail {AvailWorker}/{MaxWorker}, IO avail {AvailIo}/{MaxIo}, pending work items {Pending}",
                phase, availWorker, maxWorker, availIo, maxIo, ThreadPool.PendingWorkItemCount);
        }

        private async Task SendInitializationCommandsFastAsync(string[] commands)
        {
            if (_link?.IsOpen != true)
                throw new InvalidOperationException("Serial port is not open.");

            const int batchSize = 10;
            const int interCommandDelayMs = 10;
            const int interBatchDelayMs = 50;

            for (int i = 0; i < commands.Length; i++)
            {
                var cmd = commands[i];
                var fullCommand = cmd.EndsWith(";") ? cmd : cmd + ";";
                var commandBytes = Encoding.ASCII.GetBytes(fullCommand);

                ChangeWatch.NoteSent(fullCommand);
                _link.Write(commandBytes, 0, commandBytes.Length);

                await Task.Delay(interCommandDelayMs);

                if ((i + 1) % batchSize == 0)
                {
                    // Per-batch diagnostic: the timestamps between these lines
                    // reveal whether the burst is running at full speed (<1s
                    // total) or dilated by thread-pool starvation (issue #73).
                    LogThreadPoolState($"init-burst after cmd {i + 1}/{commands.Length}");
                    await Task.Delay(interBatchDelayMs);
                }
            }
        }

        public async Task InitializeRadioAsync()
        {
            // Information, not Warning: this whole sequence is the normal connect
            // path, and it runs once per connect. It stays in the default log
            // because it is the trace that made #73's startup hang diagnosable —
            // but a successful connect is not a warning.
            _logger.LogInformation("[CatMultiplexerService] InitializeRadioAsync starting...");
            LogThreadPoolState("init-start");
            _initializationCompletionSource = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            _logger.LogInformation("[CatMultiplexerService] Sending AI1 command...");
            await SendCommandAsync("AI1;", "Initialization", CancellationToken.None);

            _logger.LogInformation("[CatMultiplexerService] Sending {Count} initialization commands (fast mode)...",
                CatCommands.InitializationCommands.Length);
            await SendInitializationCommandsFastAsync(
                CatCommands.ForModel(CatCommands.InitializationCommands, _radioStateService.RadioModel));

            // Settle time after the fast burst before sending DT0
            await Task.Delay(100);

            LogThreadPoolState("init-burst-complete, before DT0");
            _logger.LogInformation("[CatMultiplexerService] Sending DT0 command (raw)...");

            // Send DT0 raw — do NOT use SendCommandAsync here.
            // SendCommandAsync would register "DT" in _pendingResponses, which competes
            // with OnMessageReceived dispatching to CatMessageDispatcher.
            // We only want the dispatcher path: DT0 response → HandleInitialization
            // → SignalInitializationComplete → _initializationCompletionSource.
            var dt0Bytes = Encoding.ASCII.GetBytes("DT0;");
            _link!.Write(dt0Bytes, 0, dt0Bytes.Length);

            _logger.LogInformation("[CatMultiplexerService] Waiting for DT0 response...");

            var completionTask = _initializationCompletionSource.Task;
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(5));
            var completedTask = await Task.WhenAny(completionTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                _logger.LogError("[CatMultiplexerService] !!! TIMEOUT waiting for DT0 response after 5 seconds");
                throw new TimeoutException("Timeout waiting for DT0 response from radio");
            }

            _logger.LogInformation("[CatMultiplexerService] ✓ DT0 response received, initialization complete");
        }

        public async Task ShutdownRadioAsync()
        {
            // Implementation (if needed) or leave empty
        }

        public void SignalInitializationComplete()
        {
            // Debug: these two only trace the mechanism. The outcome is already in
            // the default log either way — "DT0 response received" on success, or
            // the TIMEOUT error above. The null branch below stays at Warning
            // because that one really is a fault.
            _logger.LogDebug("[CatMultiplexerService] >>> SignalInitializationComplete called");
            if (_initializationCompletionSource != null)
            {
                _logger.LogDebug("[CatMultiplexerService] >>> Setting _initializationCompletionSource result to true");
                _initializationCompletionSource.TrySetResult(true);
            }
            else
            {
                _logger.LogWarning("[CatMultiplexerService] >>> _initializationCompletionSource is null, cannot set result");
            }
        }

        private long _tuneStartedMs = -1;

        /// <summary>
        /// When a tuner cycle was last started through YWC, by a page or by any
        /// program on its ports, as Environment.TickCount64, or null. The radio
        /// doesn't report one started on its own TUNE button. For SwrStopService.
        /// </summary>
        public long? TuneStartedMs => Interlocked.Read(ref _tuneStartedMs) is var t && t >= 0 ? t : null;

        /// <summary>AC with 2 in the last place starts a tuner cycle (3 on the FTX-1).</summary>
        internal static bool StartsTuner(string command) =>
            command.Split(';').Any(c => c.Trim() is { Length: 5 } ac
                && ac.StartsWith("AC", StringComparison.OrdinalIgnoreCase) && ac[4] is '2' or '3');

        private async Task SendToSerialPortAsync(string command, CancellationToken cancellationToken)
        {
            if (_link?.IsOpen != true)
                throw new InvalidOperationException("Serial port is not open.");

            var fullCommand = command.EndsWith(";") ? command : command + ";";
            fullCommand = NormalizeFrequencyWidth(fullCommand);
            var commandBytes = Encoding.ASCII.GetBytes(fullCommand);

            if (StartsTuner(fullCommand)) Interlocked.Exchange(ref _tuneStartedMs, Environment.TickCount64);
            ChangeWatch.NoteSent(fullCommand);
            _link.Write(commandBytes, 0, commandBytes.Length);
            await Task.Delay(15, cancellationToken);
        }
    }
}
