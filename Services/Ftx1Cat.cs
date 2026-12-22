using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Yaesu_Web_Control.Services
{
    /// <summary>What to do with one piece of CAT traffic: what goes to the radio, and what comes back to YWC.</summary>
    public readonly record struct Ftx1Exchange(string ToRadio, string ToApp)
    {
        public static readonly Ftx1Exchange Refused = new("", "?;");
        public static readonly Ftx1Exchange Nothing = new("", "");
        public static Ftx1Exchange Send(string command) => new(command, "");
    }

    /// <summary>
    /// The FTX-1 speaks nearly the same CAT as the FTdx101, but the commands
    /// that differ do so in ways that matter: PC starts with the kind of
    /// amplifier, PA is per band and not per receiver, noise blanker and noise
    /// reduction have no on/off command of their own, and VM; with nothing
    /// after it writes to a memory channel. This translates both ways, so the
    /// rest of YWC keeps one dialect. No I/O here; <see cref="Ftx1CatTransport"/>
    /// does that.
    ///
    /// Only commands listed here reach the radio. Anything else is answered
    /// "?;" as the radio itself would, because several FTdx101 commands mean
    /// something else on the FTX-1 and some of its menu reads lock it up.
    ///
    /// MAIN and SUB: the radio has been reported to start transmitting by
    /// itself when it listens on SUB with its transmitter left on MAIN (VS1
    /// with FT0), when ST1; is sent, and in single receive whatever the order.
    /// So the transmitter always moves with the side YWC selects, in an order
    /// that never passes through that state, and only once the radio has just
    /// said it is in dual receive. YWC can't switch split on.
    ///
    /// Source: the FTX-1 CAT manual (docs/manuals), and what owners report.
    /// </summary>
    public sealed class Ftx1Cat
    {
        public const string Model = "FTX-1";

        private const int MaxNbLevel = 10;
        private const int MaxNrLevel = 10;

        // The same on both radios, read and set.
        private static readonly HashSet<string> SameOnBoth = new(StringComparer.Ordinal)
        {
            "AB", "AG", "AI", "BA", "BC", "BD", "BI", "BP", "BU", "CF", "CN", "CO", "CT", "DN", "DT",
            "FA", "FB", "GT", "ID", "IS", "KM", "KP", "KR", "KS", "LK", "MA", "MB", "MD", "MG", "ML",
            "MS", "MX", "NA", "PB", "PL", "PS", "RG", "SD", "SH", "SQ", "SV", "UP", "VG",
            "VX",
        };

        // Menu items YWC may read or set, by their FTX-1 numbers. The radio has
        // been reported to lock up when some menu items with a signed value are
        // read, so nothing goes through that isn't on this list.
        private static readonly HashSet<string> MenuItems = new(StringComparer.Ordinal)
        {
            "010113", // SSB MOD SOURCE
            "010418", // DATA SHIFT
            "010514", // RTTY MARK FREQUENCY
            "010515", // RTTY SHIFT FREQUENCY
            "020115", // CW BK-IN TYPE
            "020203", // CW WEIGHT (25-45, unsigned)
        };

        private readonly object _lock = new();
        private readonly StringBuilder _fromRadio = new();

        private char? _amplifier;                           // PC P1: '1' field head, '2' SPA-1
        private readonly int[] _nbLevel = { 5, 5 };
        private readonly int[] _nrLevel = { 5, 5 };
        private readonly bool?[] _nbOn = new bool?[2];
        private readonly bool?[] _nrOn = new bool?[2];
        private readonly char[] _band = { '0', '0' };       // PA P1 for each receiver
        private readonly Func<long> _clock;
        private char? _vs;                                  // the side in use, from VS answers
        private char? _tx;                                  // the side that transmits, from FT answers
        private char? _wantedSide;                          // waiting to hear it's in dual receive
        private long _wantedAt;
        private long? _sideChangedAt;
        private readonly Queue<(char Side, long At)> _metersAsked = new();

        // How long FR; has to answer before a change of side is given up.
        private const int DualAnswerMs = 1000;
        // Transmitting this soon after a change of side, unasked, is the radio keying itself.
        private const int SelfKeyedMs = 1500;

        // An S-meter question with no answer by now is given up, so one lost
        // answer can't put every later one on the wrong meter. Under YWC's own
        // 150 ms wait, so the next question never finds an old one still here.
        private const int MeterAnswerMs = 130;

        public Ftx1Cat(Func<long>? clock = null) => _clock = clock ?? (() => Environment.TickCount64);

        private char _infoAsked = '4';

        /// <summary>True with the 10 W field head alone, false with the SPA-1 amplifier, null until PC has been read.</summary>
        public bool? FieldHeadOnly
        {
            get { lock (_lock) return _amplifier is null ? null : _amplifier == '1'; }
        }

        /// <summary>One command from YWC, with or without its semicolon.</summary>
        public Ftx1Exchange FromApp(string command)
        {
            command = command.Trim().TrimEnd(';');
            if (command.Length < 2) return Ftx1Exchange.Nothing;
            lock (_lock) return Translate(command.Substring(0, 2), command.Substring(2));
        }

        private Ftx1Exchange Translate(string letters, string body)
        {
            if (SameOnBoth.Contains(letters)) return Pass(letters + body);

            int side = body.StartsWith('1') ? 1 : 0;
            bool hasSide = body.Length > 0 && body[0] is '0' or '1';

            switch (letters)
            {
                case "PC":
                    if (body.Length == 0) return Pass("PC");
                    if (!int.TryParse(body, out var watts)) return Ftx1Exchange.Refused;
                    // Which amplifier is fitted is part of the command, so ask first.
                    if (_amplifier is null) return new Ftx1Exchange("PC;", "?;");
                    var allowed = Math.Clamp(watts, 5, _amplifier == '1' ? 10 : 100);
                    // Say so when the radio can't do what was asked, so the slider moves back.
                    return new Ftx1Exchange($"PC{_amplifier}{allowed:D3};", allowed == watts ? "" : $"PC{allowed:D3};");

                case "SM":
                    // The answer doesn't say which meter it is (see Answer), so remember.
                    if (body is not ("0" or "1")) return Ftx1Exchange.Refused;
                    ForgetOldMeterQuestions();
                    _metersAsked.Enqueue((body[0], _clock()));
                    return Pass("SM" + body);

                case "PA":
                    if (!hasSide) return Ftx1Exchange.Refused;
                    if (body.Length == 1) return Pass($"PA{_band[side]}");
                    if (body.Length != 2 || body[1] is < '0' or > '2') return Ftx1Exchange.Refused;
                    // Two amplifiers on HF and 6 m, one on VHF and UHF.
                    var amp = _band[side] != '0' && body[1] == '2' ? '1' : body[1];
                    return new Ftx1Exchange($"PA{_band[side]}{amp};", amp == body[1] ? "" : $"PA{side}{amp};");

                case "RA":
                    // One attenuator step, and no receiver to choose.
                    if (body == "0") return Pass("RA0");
                    if (body.Length != 2 || body[0] != '0') return Ftx1Exchange.Refused;
                    return body[1] switch
                    {
                        '0' or '1' => Pass("RA" + body),
                        '2' or '3' => new Ftx1Exchange("RA01;", "RA01;"),
                        _ => Ftx1Exchange.Refused,
                    };

                case "NB":
                    return OnOff("NL", body, side, hasSide, _nbLevel, "D3");
                case "NR":
                    return OnOff("RL", body, side, hasSide, _nrLevel, "D2");
                case "NL":
                    return Level("NL", body, side, hasSide, _nbLevel, _nbOn, MaxNbLevel, "D3");
                case "RL":
                    return Level("RL", body, side, hasSide, _nrLevel, _nrOn, MaxNrLevel, "D2");

                case "PR":
                    // 1 is off and 2 is on here. P1 = 1 is the microphone equalizer.
                    return body switch
                    {
                        "" or "0" => Pass("PR0"),
                        "00" => Pass("PR01"),
                        "01" => Pass("PR02"),
                        _ => Ftx1Exchange.Refused,
                    };

                case "VD":
                    if (body.Length == 0) return Pass("VD");
                    if (!int.TryParse(body, out var delay)) return Ftx1Exchange.Refused;
                    return Pass("VD" + CwBreakInCodes.SetDelayCommand(Model, delay).Substring(2).TrimEnd(';'));

                case "TX":
                    // Asked for, so a transmit answer isn't the radio keying itself.
                    if (body is "1" or "2") _sideChangedAt = null;
                    return Pass("TX" + body);

                case "VS":
                    return body switch
                    {
                        "" => Pass("VS"),
                        "0" or "1" => SelectSide(body[0]),
                        _ => Ftx1Exchange.Refused,
                    };

                case "FT":
                    // FT2/FT3 are the FTdx101's way of saying transmit on MAIN/SUB.
                    return body switch
                    {
                        "" => Pass("FT"),
                        "0" or "2" => TransmitOn('0'),
                        "1" or "3" => TransmitOn('1'),
                        _ => Ftx1Exchange.Refused,
                    };

                case "ST":
                    // Never sent: the radio's own split command has been reported
                    // to move the transmitter to SUB and key it. Switching split
                    // off brings the transmitter back to the side in use.
                    return body switch
                    {
                        "" => new Ftx1Exchange("", $"ST{(SplitOn == true ? 1 : 0)};"),
                        "0" when _vs is char inUse => TransmitOn(inUse),
                        _ => Ftx1Exchange.Refused,
                    };

                case "VM":
                    // VM; alone stores the VFO in a memory channel on this radio.
                    return body.Length == 0 ? Pass("VM000") : Ftx1Exchange.Refused;

                case "MC":
                    return body.Length == 0 ? Pass("MC0") : Ftx1Exchange.Refused;

                case "MR":
                case "MT":
                    // Reads only: three digits after the letters and nothing else.
                    return body.Length == 3 && body.All(char.IsAsciiDigit)
                        ? Pass($"{letters}00{body}")
                        : Ftx1Exchange.Refused;

                case "AC":
                    // AC002 starts a tune on other radios; the FTX-1 wants 3.
                    return body switch
                    {
                        "" or "000" or "001" => Pass("AC" + body),
                        "002" => Pass("AC003"),
                        _ => Ftx1Exchange.Refused,
                    };

                case "RS":
                    return body switch
                    {
                        "" => Pass("OS0"),
                        "0" or "1" or "2" => Pass("OS0" + body),
                        _ => Ftx1Exchange.Refused,
                    };

                case "RI":
                    if (body is not ("3" or "4")) return Ftx1Exchange.Refused;
                    _infoAsked = body[0];
                    return Pass("RI0");

                case "KY":
                    // 6-9 and A play the five texts KM; writes, 1-5 the recorded
                    // messages (FTdx101 numbering). Here that is 0 and 1.
                    if (body.Length != 1) return Ftx1Exchange.Refused;
                    return body[0] switch
                    {
                        '0' => Pass("KY00"),
                        >= '1' and <= '5' => Pass("KY1" + body),
                        >= '6' and <= '9' => Pass("KY0" + (char)(body[0] - 5)),
                        'A' => Pass("KY05"),
                        _ => Ftx1Exchange.Refused,
                    };

                case "IF":
                    return body.Length == 0 ? Pass("IF") : Ftx1Exchange.Refused;

                case "RM":
                    return body.Length == 1 && body[0] is >= '0' and <= '8' ? Pass("RM" + body) : Ftx1Exchange.Refused;

                case "EX":
                    return body.Length >= 6 && MenuItems.Contains(body.Substring(0, 6))
                        ? Pass("EX" + body)
                        : Ftx1Exchange.Refused;

                default:
                    return Ftx1Exchange.Refused;
            }
        }

        private void ForgetOldMeterQuestions()
        {
            while (_metersAsked.TryPeek(out var asked) && _clock() - asked.At > MeterAnswerMs)
                _metersAsked.Dequeue();
        }

        private bool? SplitOn => _vs is null || _tx is null ? null : _vs != _tx;

        // Split isn't offered, so the only side it may transmit on is the one in use.
        private Ftx1Exchange TransmitOn(char side) =>
            side == _vs ? SelectSide(side) : Ftx1Exchange.Refused;

        private Ftx1Exchange SelectSide(char side)
        {
            if (_vs == side && _tx == side) return Ftx1Exchange.Nothing;
            // Dual or single receive can be changed on the radio at any time,
            // so ask every time; the FR answer sends the change or refuses it.
            _wantedSide = side;
            _wantedAt = _clock();
            return Pass("FR");
        }

        private static Ftx1Exchange Pass(string command) => Ftx1Exchange.Send(command + ";");

        // NB and NR: the radio has only the level, where 0 is off.
        private static Ftx1Exchange OnOff(string letters, string body, int side, bool hasSide, int[] levels, string format)
        {
            if (!hasSide) return Ftx1Exchange.Refused;
            if (body.Length == 1) return Pass($"{letters}{side}");
            return body.Substring(1) switch
            {
                "0" => Pass($"{letters}{side}{0.ToString(format)}"),
                "1" => Pass($"{letters}{side}{levels[side].ToString(format)}"),
                _ => Ftx1Exchange.Refused,
            };
        }

        private static Ftx1Exchange Level(string letters, string body, int side, bool hasSide,
            int[] levels, bool?[] on, int max, string format)
        {
            if (!hasSide) return Ftx1Exchange.Refused;
            if (body.Length == 1) return Pass($"{letters}{side}");
            if (!int.TryParse(body.AsSpan(1), out var level)) return Ftx1Exchange.Refused;
            levels[side] = Math.Clamp(level, 1, max);
            // Sending a level switches the function on, so while it's off the
            // level is kept for the next time it is switched on.
            if (on[side] == false)
                return new Ftx1Exchange("", $"{letters}{side}{levels[side].ToString(format)};");
            return Pass($"{letters}{side}{levels[side].ToString(format)}");
        }

        /// <summary>
        /// Whatever has arrived from the radio, which may be part of a message or
        /// several. ToRadio is a follow-up question, usually empty.
        /// </summary>
        public Ftx1Exchange FromRadio(string data)
        {
            var toApp = new StringBuilder();
            var toRadio = new StringBuilder();
            lock (_lock)
            {
                foreach (var ch in data)
                {
                    if (ch != ';') { _fromRadio.Append(ch); continue; }
                    var message = _fromRadio.ToString().Trim();
                    _fromRadio.Clear();
                    if (message.Length > 0) Answer(message, toApp, toRadio);
                }
                // No message is this long: noise, or the wrong speed.
                if (_fromRadio.Length > 256) _fromRadio.Clear();
            }
            return new Ftx1Exchange(toRadio.ToString(), toApp.ToString());
        }

        private void Answer(string message, StringBuilder toApp, StringBuilder toRadio)
        {
            void Say(string text) => toApp.Append(text).Append(';');

            var letters = message.Length >= 2 ? message.Substring(0, 2) : message;
            var body = message.Length > 2 ? message.Substring(2) : "";
            int side = body.StartsWith('1') ? 1 : 0;

            switch (letters)
            {
                case "FA" or "FB":
                    if (long.TryParse(body, out var hz))
                    {
                        var receiver = letters == "FB" ? 1 : 0;
                        var band = BandGroup(hz);
                        if (_band[receiver] != band)
                        {
                            // Each group has its own preamp setting.
                            _band[receiver] = band;
                            toRadio.Append("PA").Append(band).Append(';');
                        }
                    }
                    Say(message);
                    break;

                case "SM":
                    // A real FTX-1 answers SM1; with SUB's reading but labels it
                    // SM0 (owner's log, 2026-12-17). It answers in the order it
                    // was asked and never sends the meter unasked, so the label
                    // comes from the question.
                    ForgetOldMeterQuestions();
                    if (body.Length >= 2 && _metersAsked.TryDequeue(out var meter))
                        Say("SM" + meter.Side + body.Substring(1));
                    break;

                case "PC":
                    if (body.Length >= 2 && body[0] is '1' or '2'
                        && double.TryParse(body.AsSpan(1), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var watts))
                    {
                        _amplifier = body[0];
                        Say($"PC{(int)Math.Round(watts, MidpointRounding.AwayFromZero):D3}");
                    }
                    break;

                case "PA":
                    if (body.Length >= 2)
                    {
                        for (int r = 0; r < 2; r++)
                            if (_band[r] == body[0]) Say($"PA{r}{body[1]}");
                    }
                    break;

                case "NL":
                    AnswerLevel("NB", "NL", body, side, _nbLevel, _nbOn, "D3", Say);
                    break;
                case "RL":
                    AnswerLevel("NR", "RL", body, side, _nrLevel, _nrOn, "D2", Say);
                    break;

                case "PR":
                    if (body.Length >= 2 && body[0] == '0') Say(body[1] == '2' ? "PR01" : "PR00");
                    break;

                case "VD":
                    if (CwBreakInCodes.ParseDelayMs("SD" + body) is int ms) Say($"VD{ms:D4}");
                    break;

                case "FT":
                    if (body.Length == 1) _tx = body[0] == '1' ? '1' : '0';
                    Say(message);
                    if (SplitOn is bool split) Say(split ? "ST1" : "ST0");
                    break;

                case "VS":
                    if (body.Length == 1) _vs = body[0] == '1' ? '1' : '0';
                    Say(message);
                    if (SplitOn is bool splitNow) Say(splitNow ? "ST1" : "ST0");
                    break;

                case "FR":
                    if (_wantedSide is not char wanted) break;
                    _wantedSide = null;
                    if (_clock() - _wantedAt > DualAnswerMs) break;
                    if (body != "00")
                    {
                        // Single receive. Refuse, then put the app right about the side in use.
                        Say("?");
                        if (_vs is not null) Say("VS" + _vs);
                        if (_tx is not null) Say("FT" + _tx);
                        break;
                    }
                    // Never SUB in use with the transmitter on MAIN, not even in between.
                    toRadio.Append(wanted == '1' ? "FT1;VS1;" : "VS0;FT0;").Append("VS;FT;");
                    _vs = _tx = null;
                    _sideChangedAt = _clock();
                    break;

                case "TX":
                    if (body.Length > 0 && body[0] != '0' && _sideChangedAt is long changed
                        && _clock() - changed <= SelfKeyedMs)
                        toRadio.Append("TX0;");
                    Say(message);
                    break;

                case "ST":
                case "VM":
                    break;      // nothing in YWC should act on these

                case "OS":
                    if (body.Length >= 2 && body[0] == '0') Say("RS" + body[1]);
                    break;

                case "RI":
                    // RI0 then: high SWR, record/play (1 recording, 2 playing), ...
                    if (body.Length >= 3)
                        Say($"RI{_infoAsked}{(body[2] == (_infoAsked == '3' ? '1' : '2') ? '1' : '0')}");
                    break;

                case "MC":
                    if (body.Length == 6 && body[0] == '0') Say("MC" + ShortChannel(body.Substring(1)));
                    break;

                // A memory channel is five characters here and three elsewhere.
                case "IF":
                case "MR":
                    if (body.Length > 5) Say(letters + ShortChannel(body.Substring(0, 5)) + body.Substring(5));
                    break;

                case "MT":
                    // Only the name; elsewhere the whole channel with the name at 28.
                    if (body.Length >= 5)
                        Say(("MT" + ShortChannel(body.Substring(0, 5))).PadRight(28)
                            + body.Substring(5).PadRight(13).Substring(0, 13));
                    break;

                default:
                    Say(message);
                    break;
            }
        }

        // The last three characters, unless that would lose something.
        private static string ShortChannel(string channel) =>
            channel.StartsWith("00", StringComparison.Ordinal) || !char.IsAsciiDigit(channel[0])
                ? channel.Substring(2)
                : channel;

        private static void AnswerLevel(string onOff, string letters, string body, int side,
            int[] levels, bool?[] on, string format, Action<string> say)
        {
            if (body.Length < 2 || !int.TryParse(body.AsSpan(1), out var level)) return;
            on[side] = level > 0;
            if (level > 0) levels[side] = level;
            say($"{onOff}{side}{(level > 0 ? 1 : 0)}");
            say($"{letters}{side}{levels[side].ToString(format)}");
        }

        /// <summary>PA P1 for a frequency: 0 HF and 6 m, 1 VHF, 2 UHF.</summary>
        public static char BandGroup(long hz) => hz < 76_000_000 ? '0' : hz < 300_000_000 ? '1' : '2';
    }

    /// <summary>Puts <see cref="Ftx1Cat"/> between YWC and the COM port, or the simulated radio.</summary>
    public sealed class Ftx1CatTransport : ICatTransport
    {
        private readonly ICatTransport _inner;
        private readonly ILogger? _logger;
        private readonly Ftx1Cat _cat = new();
        private readonly object _writeLock = new();

        public Ftx1CatTransport(ICatTransport inner, ILogger? logger = null)
        {
            _inner = inner;
            _logger = logger;
            _inner.DataReceived += data =>
            {
                var text = Received(data);
                if (text.Length > 0) DataReceived?.Invoke(text);
            };
        }

        public string PortName => _inner.PortName;
        public int BaudRate => _inner.BaudRate;
        public bool IsOpen => _inner.IsOpen;
        public int BytesToRead => _inner.BytesToRead;
        public event Action<string>? DataReceived;

        public void Open() => _inner.Open();
        public string ReadExisting() => Received(_inner.ReadExisting());
        public void Close() => _inner.Close();
        public bool RaiseRts() => _inner.RaiseRts();
        public void LowerRts() => _inner.LowerRts();
        public void Dispose() => _inner.Dispose();

        public void Write(byte[] buffer, int offset, int count)
        {
            var answers = new StringBuilder();
            foreach (var command in Encoding.ASCII.GetString(buffer, offset, count)
                         .Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var exchange = _cat.FromApp(command);
                if (exchange.ToRadio.Length > 0) Send(exchange.ToRadio);
                if (exchange.ToApp == "?;")
                    _logger?.LogDebug("[FTX-1] {Command} has no equivalent on this radio, not sent", command);
                answers.Append(exchange.ToApp);
            }
            if (answers.Length > 0) DataReceived?.Invoke(answers.ToString());
        }

        private string Received(string data)
        {
            if (string.IsNullOrEmpty(data)) return string.Empty;
            var exchange = _cat.FromRadio(data);
            if (exchange.ToRadio.Length > 0)
            {
                // The port may be closing while its last bytes arrive.
                try { if (_inner.IsOpen) Send(exchange.ToRadio); }
                catch (Exception ex) { _logger?.LogDebug(ex, "[FTX-1] Follow-up read not sent"); }
            }
            return exchange.ToApp;
        }

        private void Send(string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            lock (_writeLock) _inner.Write(bytes, 0, bytes.Length);
        }
    }
}
