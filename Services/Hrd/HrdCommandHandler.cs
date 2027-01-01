using System.Globalization;

namespace Yaesu_Web_Control.Services.Hrd
{
    /// <summary>What the HRD server needs from the radio. Receive only: there is no transmit here.</summary>
    public interface IHrdRadio
    {
        /// <summary>The radio's name, as HRD lists it ("FTdx101MP").</summary>
        string RadioName { get; }
        Task<long> GetFrequencyAsync(bool vfoB, CancellationToken ct);
        /// <summary>VFO A's mode as YWC names it (USB, CW-U, DATA-U ...), or "" if unknown.</summary>
        Task<string> GetModeAsync(CancellationToken ct);
        /// <summary>False when the radio can't tune there (nothing is sent).</summary>
        Task<bool> SetFrequencyAsync(long hz, bool vfoB, CancellationToken ct);
        Task SetModeAsync(string yaesuMode, CancellationToken ct);
    }

    /// <summary>
    /// Answers the text commands of HRD Rig Control's IP server, for HRD
    /// Logbook: the radio's name, frequency and mode, and setting frequency
    /// and mode (a spot clicked in Logbook's DX cluster pane). It offers no
    /// buttons and no sliders, and never transmits: a request to press a
    /// button (TX, Tune ...) is refused and logged.
    ///
    /// Commands may start with a context "[1] "; that part is ignored.
    /// Anything it doesn't know is reported through <see cref="OnUnknown"/>,
    /// so a tester's log shows what Logbook asked for.
    /// </summary>
    public sealed class HrdCommandHandler
    {
        public const string Ok = "OK";
        public const string Error = "ERROR";
        public const string ModeDropdown = "Mode";

        /// <summary>The mode names offered, as the Yaesu shows them.</summary>
        public static readonly string[] Modes =
        {
            "LSB", "USB", "CW-U", "CW-L", "AM", "AM-N", "FM", "FM-N",
            "RTTY-L", "RTTY-U", "DATA-L", "DATA-U", "DATA-FM", "DATA-FM-N", "PSK",
        };

        private readonly IHrdRadio _radio;

        public HrdCommandHandler(IHrdRadio radio) => _radio = radio;

        /// <summary>A command this handler doesn't know.</summary>
        public Action<string>? OnUnknown { get; set; }
        /// <summary>A command that changed the radio (frequency or mode).</summary>
        public Action<string>? OnSet { get; set; }
        /// <summary>A button press it refused (it never presses buttons).</summary>
        public Action<string>? OnButtonRefused { get; set; }

        public async Task<string> HandleAsync(string raw, CancellationToken ct)
        {
            // HRD Logbook v6 sends several commands in one message, separated
            // by tabs ("[1] get dropdowns<TAB>[1] get buttons<TAB>[1] get sliders"),
            // and HRD Rig Control answers each in turn, joined by tabs the same
            // way (Bruce VK2RT's check against Rig Control v6.10, 2026-12-17).
            if (raw.Contains('\t'))
            {
                var parts = raw.Split('\t');
                var answers = new string[parts.Length];
                for (var i = 0; i < parts.Length; i++)
                    answers[i] = await HandleOneAsync(parts[i], ct);
                return string.Join("\t", answers);
            }
            return await HandleOneAsync(raw, ct);
        }

        private async Task<string> HandleOneAsync(string raw, CancellationToken ct)
        {
            var text = StripContext(raw.Trim());
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < 2)
            {
                OnUnknown?.Invoke(raw);
                return "";
            }
            var verb = words[0].ToLowerInvariant();
            var what = words[1].ToLowerInvariant();
            var args = words.Skip(2).Select(Unbrace).ToArray();

            if (verb == "get")
            {
                switch (what)
                {
                    case "context": return "1";
                    case "id": return "Ham Radio Deluxe";
                    case "version": return "v6.8.0.0";
                    case "radios": return "1:" + RadioName();
                    case "radio": return RadioName();
                    case "vfo-count": return "2";
                    case "buttons": return "";
                    case "sliders": return "";
                    case "dropdowns": return ModeDropdown;
                    case "dropdown-list":
                        return IsModeDropdown(args) ? string.Join(",", Modes) : "";
                    case "dropdown-text":
                        if (!IsModeDropdown(args)) return "";
                        var mode = await _radio.GetModeAsync(ct);
                        return ModeDropdown + ":" + (mode.Length > 0 ? mode : "USB");
                    case "frequency":
                        return (await _radio.GetFrequencyAsync(false, ct)).ToString(CultureInfo.InvariantCulture);
                    case "frequencies":
                        var a = await _radio.GetFrequencyAsync(false, ct);
                        var b = await _radio.GetFrequencyAsync(true, ct);
                        return a.ToString(CultureInfo.InvariantCulture) + "-" + b.ToString(CultureInfo.InvariantCulture);
                    case "button-select":
                        return "0";
                    case "freqt":
                        return await FreqStatusAsync(ct) + "$XML-ordered";
                    case "freqx":
                        return await FreqStatusAsync(ct);
                }
            }
            else if (verb == "set")
            {
                switch (what)
                {
                    case "frequency-hz":
                        if (args.Length < 1 || ParseHz(args[0]) is not { } hz) break;
                        OnSet?.Invoke(text);
                        return await _radio.SetFrequencyAsync(hz, false, ct) ? Ok : Error;
                    case "spot-hz":
                    {
                        // set spot-hz <Hz> 0 <mode> normal: HRD Logbook v6, for a spot
                        // clicked in its DX cluster pane (from a user's log, 2026-12-30).
                        // What the 0 and "normal" mean isn't known, so they are ignored.
                        // Frequency first: on a new band the radio may bring its own mode.
                        // Then again after the mode: a change of sideband moved a user's
                        // FTDX10 1.4 kHz off the spot (2026-12-31).
                        if (args.Length < 1 || ParseHz(args[0]) is not { } spotHz) break;
                        OnSet?.Invoke(text);
                        if (!await _radio.SetFrequencyAsync(spotHz, false, ct)) return Error;
                        if (args.Length > 2 && ToYaesuMode(args[2].Replace('~', ' ')) is { } spotMode)
                        {
                            await _radio.SetModeAsync(spotMode, ct);
                            if (!await _radio.SetFrequencyAsync(spotHz, false, ct)) return Error;
                        }
                        return Ok;
                    }
                    case "frequencies-hz":
                    {
                        if (args.Length < 2 || ParseHz(args[0]) is not { } fa || ParseHz(args[1]) is not { } fb) break;
                        OnSet?.Invoke(text);
                        if (!await _radio.SetFrequencyAsync(fa, false, ct)) return Error;
                        var nowB = await _radio.GetFrequencyAsync(true, ct);
                        if (fb != nowB && !await _radio.SetFrequencyAsync(fb, true, ct)) return Error;
                        return Ok;
                    }
                    case "dropdown":
                    {
                        // set dropdown <name> <text> <index>, spaces in names written as ~
                        if (args.Length < 2 || !IsModeDropdown(args)) break;
                        var yaesu = ToYaesuMode(args[1].Replace('~', ' '));
                        if (yaesu is null) return Error;
                        OnSet?.Invoke(text);
                        await _radio.SetModeAsync(yaesu, ct);
                        return Ok;
                    }
                    case "button-select":
                        OnButtonRefused?.Invoke(text);
                        return Error;
                }
            }

            OnUnknown?.Invoke(text);
            return "";
        }

        /// <summary>
        /// The answer to "get freqx", which HRD Logbook v6 polls for the
        /// frequency and mode: fields joined by '$'. As HRD Rig Control v6.10
        /// gave it for an FTDX-101D on 40 m LSB:
        /// "7057190$7165000$0$LSB$&lt;modes&gt;$LSB$&lt;modes&gt;$0"
        /// = VFO A Hz, VFO B Hz, ?, VFO A mode, mode list, VFO B mode, mode
        /// list, ?. "get freqt" is the same plus "$XML-ordered". The two
        /// unknown fields were 0 there and are sent as 0. YWC has only VFO A's
        /// mode here, so it is sent for both VFOs. Mode names are HRD's (CW,
        /// RTTY-LSB ...), since this is where Logbook takes the mode from.
        /// </summary>
        private async Task<string> FreqStatusAsync(CancellationToken ct)
        {
            var a = await _radio.GetFrequencyAsync(false, ct);
            var b = await _radio.GetFrequencyAsync(true, ct);
            var mode = await _radio.GetModeAsync(ct);
            var hrdMode = ToHrdModeName(mode.Length > 0 ? mode : "USB");
            var list = string.Join(",", Modes.Select(ToHrdModeName));
            return string.Join("$",
                a.ToString(CultureInfo.InvariantCulture),
                b.ToString(CultureInfo.InvariantCulture),
                "0", hrdMode, list, hrdMode, list, "0");
        }

        /// <summary>YWC's mode name as HRD Rig Control shows it: CW-U is "CW", RTTY-L "RTTY-LSB", RTTY-U "RTTY-USB".</summary>
        internal static string ToHrdModeName(string mode) => mode switch
        {
            "CW-U" => "CW",
            "RTTY-L" => "RTTY-LSB",
            "RTTY-U" => "RTTY-USB",
            _ => mode,
        };

        private string RadioName()
        {
            var name = _radio.RadioName;
            return string.IsNullOrWhiteSpace(name) ? "Yaesu" : name.Replace(',', ' ').Replace(':', ' ');
        }

        /// <summary>"[1] get frequency" becomes "get frequency".</summary>
        internal static string StripContext(string text)
        {
            if (text.StartsWith('[') && text.IndexOf(']') is var close and > 0)
                return text[(close + 1)..].TrimStart();
            return text;
        }

        private static string Unbrace(string word) =>
            word.Length >= 2 && word[0] == '{' && word[^1] == '}' ? word[1..^1] : word;

        /// <summary>"Mode", "Main Mode" or "Mode A": HRD's names for the mode list.</summary>
        private static bool IsModeDropdown(string[] args)
        {
            if (args.Length == 0) return false;
            var name = args[0].Replace('~', ' ').Trim();
            return name.Equals("Mode", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Main Mode", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Mode A", StringComparison.OrdinalIgnoreCase);
        }

        private static long? ParseHz(string s) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d > 0
                ? (long)Math.Round(d)
                : null;

        /// <summary>
        /// A mode name from HRD or a logger to YWC's name, or null if it isn't
        /// one. Takes the Yaesu names offered in <see cref="Modes"/> and the
        /// names other programs use (CW-R, PKT-U, DATA-USB, RTTY-USB ...).
        /// </summary>
        internal static string? ToYaesuMode(string name)
        {
            var n = name.Trim().ToUpperInvariant();
            if (Modes.Contains(n)) return n;
            return n switch
            {
                "CW" or "CWU" or "CW-USB" => "CW-U",
                "CW-R" or "CWR" or "CWL" or "CW-LSB" => "CW-L",
                "RTTY" or "RTTY-LSB" or "FSK" => "RTTY-L",
                "RTTY-R" or "RTTY-USB" or "FSK-R" => "RTTY-U",
                "PKT-U" or "PKTUSB" or "DATA-USB" or "USB-D" or "DIGU" or "DATA" => "DATA-U",
                "PKT-L" or "PKTLSB" or "DATA-LSB" or "LSB-D" or "DIGL" => "DATA-L",
                "PKT-FM" or "PKTFM" or "FM-D" => "DATA-FM",
                "NFM" or "FMN" => "FM-N",
                "AMN" => "AM-N",
                _ => null,
            };
        }
    }
}
