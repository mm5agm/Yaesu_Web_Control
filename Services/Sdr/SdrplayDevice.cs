// Yaesu Web Control – SDRplay Device (P/Invoke into sdrplay_api.dll)
// Implements ISdrDevice using the SDRplay API v3.
// The SDRplay API is callback-based; this class bridges the native callback
// thread to the managed consumer via a System.Threading.Channels.Channel<float[]>.
//
// Native struct layout (sdrplay_api_DeviceT, 96 bytes, x64):
//   Offset  0 : SerNo[64]          — ANSI serial number
//   Offset 64 : hwVer (byte)       — hardware version code
//   Offset 68 : tuner  (int)
//   Offset 72 : rspDuoMode (int)
//   Offset 76 : valid  (byte)
//   Offset 80 : rspDuoSampleFreq (double)
//   Offset 88 : Dev  (HANDLE / IntPtr)
//
// sdrplay_api_DeviceParamsT pointer layout (returned by GetDeviceParams):
//   Offset  0 : devParams*        → sdrplay_api_DevParamsT*
//   Offset  8 : rxChannelA*       → sdrplay_api_RxChannelParamsT*
//   Offset 16 : rxChannelB*       → sdrplay_api_RxChannelParamsT* (null for non-RSPduo)
//
// Within sdrplay_api_DevParamsT:
//   Offset 0 : ppm (double)
//   Offset 8 : fsFreq.fsHz (double)  ← sample rate
//
// Within sdrplay_api_RxChannelParamsT.tunerParams (from sdrplay_api_tuner.h):
//   Offset  0 : bwType (int)
//   Offset  4 : ifType (int)
//   Offset  8 : loMode (int)
//   Offset 12 : gain   (24 bytes)
//     gain.gRdB      @ 12  (int)
//     gain.LNAstate  @ 16  (unsigned char — NOT int)
//     gain.syncUpdate@ 17  (unsigned char)
//     gain.minGr     @ 20  (int, enum)
//     gain.gainVals  @ 24  (3 × float)
//   Offset 40 : rfFreq.rfHz (double)  ← sizeof(RfFreqT)=16 (double+uchar+7B tail padding)
//   Offset 56 : dcOffsetTuner (12 bytes) → refreshRateTime @ 64
//   Offset 72 : ctrlParams.dcOffset (2B) then ctrlParams.decimation (3B)

using System.Runtime.InteropServices;
using System.Threading.Channels;

namespace Yaesu_Web_Control.Services.Sdr
{
    public sealed class SdrplayDevice : ISdrDevice
    {
        // ── Constants ────────────────────────────────────────────────────────────

        private const string DllName             = "sdrplay_api";
        private const int    DeviceStructSize    = 96;
        private const int    MaxDevices          = 4;

        private static readonly object _scanLock = new();
        private const int    DevHandleOffset     = 88;
        private const int    HwVerOffset         = 64;
        private const int    DevParamsOffset     = 0;   // within DeviceParamsT
        private const int    RxChannelAOffset    = 8;   // within DeviceParamsT
        private const int    RxChannelBOffset    = 16;  // within DeviceParamsT (RSPduo only, else null)
        private const int    TunerOffset         = 68;  // DeviceT.tuner (sdrplay_api_TunerSelectT)
        private const int    RspDuoModeOffset    = 72;  // DeviceT.rspDuoMode (sdrplay_api_RspDuoModeT)
        private const byte   HwVerRspDuo         = 3;   // SDRPLAY_RSPduo_ID
        private const int    Tuner_A             = 1;   // sdrplay_api_Tuner_A  = RSPduo "Tuner 1"
        private const int    Tuner_B             = 2;   // sdrplay_api_Tuner_B  = RSPduo "Tuner 2"
        private const int    RspDuoMode_Single   = 1;   // sdrplay_api_RspDuoMode_Single_Tuner
        // Key suffix selecting the RSPduo's second tuner: "sdrplay:hw3-<serial>-t2".
        // No suffix (or "-t1") means Tuner 1, so keys saved before the suffix
        // existed keep working and keep meaning Tuner 1.
        private const string Tuner2KeySuffix     = "-t2";
        private const string Tuner1KeySuffix     = "-t1";
        private const int    FsHzOffset          = 8;   // within DevParamsT
        private const int    RfHzOffset          = 40;  // tunerParams.rfFreq.rfHz — gain(24)+pad(4) after loMode offset 12
        private const int    CallbackFnsSize     = 24;  // 3 × IntPtr

        // Offsets within sdrplay_api_RxChannelParamsT (= tunerParams is first member at offset 0).
        // tunerParams layout: bwType(0) ifType(4) loMode(8) gain(12…35) rfFreq.rfHz(40)
        // gain.LNAstate is unsigned char at gain+4 — Marshal.WriteInt32 writes 4 bytes but
        // the next fields (syncUpdate uchar, 2-byte padding) are all safely zeroed that way.
        private const int    BwTypeOffset        = 0;   // sdrplay_api_Bw_MHzT (int)
        private const int    IfTypeOffset        = 4;   // sdrplay_api_If_kHzT (int)
        private const int    LoModeOffset        = 8;   // sdrplay_api_LoModeT (int)
        private const int    GrDbOffset          = 12;  // gain.gRdB     (int) — first field
        private const int    LnaStateOffset      = 16;  // gain.LNAstate (int) — second field

        // sdrplay_api_ControlParamsT starts at rxChannelA (or rxChannelB) + 72 (= sizeof TunerParamsT).
        // sizeof(TunerParamsT) = 72 because RfFreqT (double+uchar) has 7 bytes tail padding
        // → sizeof(RfFreqT)=16, dcOffsetTuner starts at 56, ends at 68, padded to 72.
        //   ctrlParams.dcOffset.DCenable           @ 72
        //   ctrlParams.dcOffset.IQenable           @ 73
        //   ctrlParams.decimation.enable           @ 74
        //   ctrlParams.decimation.decimationFactor @ 75
        //   ctrlParams.decimation.wideBandSignal   @ 76
        private const int    DcEnableOffset         = 72;
        private const int    IqEnableOffset         = 73;
        private const int    DecimationEnableOffset = 74;
        private const int    DecimationFactorOffset = 75;
        private const int    WideBandSignalOffset   = 76;
        // ctrlParams.agc (sdrplay_api_AgcT) follows decimation, aligned to 4:
        //   agc.enable (enum sdrplay_api_AgcControlT, int) @ 80
        //   agc.setPoint_dBfs (int)                        @ 84
        private const int    AgcEnableOffset        = 80;
        private const int    AgcSetPointOffset      = 84;

        // Overload guard (see OnPowerOverload). Values from sdrplay_api.h and
        // sdrplay_api_callback.h.
        private const int    EventGainChange          = 0;           // sdrplay_api_GainChange
        private const int    EventPowerOverloadChange = 1;           // sdrplay_api_PowerOverloadChange
        private const int    OverloadDetected         = 0;           // sdrplay_api_Overload_Detected
        private const int    UpdateTunerGr            = 0x00008000;  // sdrplay_api_Update_Tuner_Gr
        private const int    UpdateCtrlOverloadMsgAck = 0x04000000;  // sdrplay_api_Update_Ctrl_OverloadMsgAck
        private const int    UpdateExt1None           = 0;
        private const int    UpdateTunerDcOffset      = 0x00100000;  // sdrplay_api_Update_Tuner_DcOffset
        private const int    UpdateCtrlDcIq           = 0x00400000;  // sdrplay_api_Update_Ctrl_DCoffsetIQimbalance
        private const int    DcCalOffset              = 56;          // tunerParams.dcOffsetTuner.dcCal (uchar), speedUp @ 57
        private const int    RecoveryTickMs           = 5000;        // how often OverloadGainPolicy.OnTick runs
        private const int    OverloadSettleMs         = 300;         // wait after each step for Corrected

        // sdrplay_api_Bw_MHzT enum values (numeric value = bandwidth in kHz).
        private const int    BW_0_200            = 200;
        private const int    BW_0_300            = 300;
        private const int    BW_0_600            = 600;
        private const int    BW_1_536            = 1536;
        private const int    BW_5_000            = 5000;
        private const int    BW_8_000            = 8000;

        // sdrplay_api_If_kHzT enum values (numeric value = IF in kHz).
        private const int    IF_ZERO             = 0;
        private const int    IF_0_450            = 450;
        private const int    IF_2_048            = 2048;

        // Key prefix that identifies SDRplay devices across the codebase.
        public const string KeyPrefix = "sdrplay:";

        // ── P/Invoke declarations ────────────────────────────────────────────────

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_Open();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_Close();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_GetDevices(
            IntPtr devices, ref uint numDevices, uint maxNumDevices);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_SelectDevice(IntPtr device);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_ReleaseDevice(IntPtr device);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_GetDeviceParams(
            IntPtr dev, out IntPtr deviceParams);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_Init(
            IntPtr dev, IntPtr callbackFns, IntPtr cbContext);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_Uninit(IntPtr dev);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sdrplay_api_Update(
            IntPtr dev, int tuner, int reasonForUpdate, int reasonForUpdateExt1);

        // Returns a pointer to sdrplay_api_ErrorInfoT (owned by the API, do not free).
        // ErrorInfoT layout: file[256] @ 0, function[256] @ 256, line(int) @ 512, message[1024] @ 516
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sdrplay_api_GetLastError(IntPtr device);

        // ── Callback delegates (must stay rooted to prevent GC) ─────────────────

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void StreamCallbackDelegate(
            IntPtr xi, IntPtr xq,
            IntPtr streamCbParams,
            uint numSamples,
            uint reset,
            IntPtr cbContext);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void EventCallbackDelegate(
            int eventId, int tuner, IntPtr eventParams, IntPtr cbContext);

        // ── Instance state ────────────────────────────────────────────────────────

        public string Key   { get; }
        public string Label { get; private set; }

        // Replaced in Configure with one sized to the sample rate.
        private Channel<float[]> _channel;

        private Channel<float[]> NewChannel(int capacity) =>
            Channel.CreateBounded<float[]>(new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest
            }, dropped =>
            {
                Interlocked.Increment(ref _droppedFrames);
                _pool.Enqueue(dropped);
            });

        // Recycled: about 10,000 frames a second at 10 MS/s.
        private readonly System.Collections.Concurrent.ConcurrentQueue<float[]> _pool = new();
        private long _droppedFrames;   // frames the consumer was too slow to take; logged by Stop

        private short[] _iBuf = [];
        private short[] _qBuf = [];

        // Config (set in Configure, read in callback)
        private int     _fftSize;
        private float[] _accumBuffer = [];
        private int     _accumOffset;

        // Native handles
        private IntPtr _deviceStructPtr;  // unmanaged copy of the selected DeviceT
        private IntPtr _devHandle;        // Dev field from DeviceT (HANDLE)
        private IntPtr _callbackFnsPtr;   // unmanaged CallbackFnsT struct

        // Kept from Configure so the applied tuner settings can be read back
        // after Init. The API hands out pointers to its own live structures,
        // so if it rejects or rewrites a value, reading these afterwards shows
        // it — the return code alone does not.
        private IntPtr _devParamsPtr;
        private IntPtr _rxChannelPtr;     // rxChannelA, or rxChannelB for an RSPduo on Tuner 2
        private int    _tunerSelect = Tuner_A; // for sdrplay_api_Update
        private readonly OverloadGainPolicy _gain = new(); // guarded by _gainLock
        private System.Threading.Timer? _recoveryTimer;
        private readonly object _gainLock = new();
        private volatile bool _overloaded;     // between Detected and Corrected events
        private int    _guardRunning;          // 1 while OnPowerOverload is stepping
        private GCHandle _selfHandle;     // pins 'this' for native callback context

        // Delegate fields — kept alive by the instance
        private StreamCallbackDelegate? _streamDelegate;
        private EventCallbackDelegate?  _eventDelegate;

        private bool _apiOpen;
        private bool _streaming;
        private bool _disposed;

        // ── Constructor ───────────────────────────────────────────────────────────

        /// <summary>
        /// Creates a device wrapper for the given key.
        /// <para>
        /// Key format (v2.3.0+): <c>sdrplay:hw&lt;hwVer&gt;-&lt;serialNumber&gt;</c>
        /// — e.g. <c>sdrplay:hw6-2405242660</c> for an RSP1B.
        /// </para>
        /// <para>
        /// Legacy format (v2.2.x and earlier): <c>sdrplay:&lt;serialNumber&gt;</c>.
        /// Still accepted for backward compatibility — matched on serial only.
        /// </para>
        /// </summary>
        public SdrplayDevice(string key)
        {
            if (!key.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"Key must start with '{KeyPrefix}'.", nameof(key));

            Key   = key;
            Label = key;   // Placeholder; updated to the full model name in Configure().
            _channel = NewChannel(4);   // replaced in Configure with one sized to the sample rate
        }

        /// <summary>
        /// Parses a device key into hwVer (or null for legacy keys), serial and
        /// the RSPduo tuner (1 or 2; always 1 for anything that is not an RSPduo).
        /// New: "sdrplay:hw6-2405242660"     -> (6, "2405242660", 1)
        /// Duo: "sdrplay:hw3-2234077E34-t2"  -> (3, "2234077E34", 2)
        /// Old: "sdrplay:2405242660"         -> (null, "2405242660", 1)
        /// </summary>
        private static (byte? hwVer, string serial, int tuner) ParseKey(string key)
        {
            string body = key[KeyPrefix.Length..];
            int tuner = 1;
            if (body.EndsWith(Tuner2KeySuffix, StringComparison.OrdinalIgnoreCase))
            {
                tuner = 2;
                body  = body[..^Tuner2KeySuffix.Length];
            }
            else if (body.EndsWith(Tuner1KeySuffix, StringComparison.OrdinalIgnoreCase))
            {
                body  = body[..^Tuner1KeySuffix.Length];
            }

            // New format: "hw<digits>-<serial>"
            if (body.StartsWith("hw", StringComparison.OrdinalIgnoreCase))
            {
                int dash = body.IndexOf('-');
                if (dash > 2 &&
                    byte.TryParse(body.AsSpan(2, dash - 2), out byte hw))
                {
                    return (hw, body[(dash + 1)..], tuner);
                }
            }
            return (null, body, tuner);
        }

        // ── Public API ────────────────────────────────────────────────────────────

        // Where the official SDRplay API is installed on Windows x64: the
        // installer's registry entry first, then the Program Files defaults.
        private static string[] KnownDllPaths() =>
            SdrplayDllResolver.StandardInstallDirs()
                .Select(dir => Path.Combine(dir, "x64", "sdrplay_api.dll"))
                .ToArray();

        /// <summary>
        /// Returns all connected SDRplay devices.
        /// <paramref name="diagnosticNote"/> receives a plain-English explanation
        /// of any problem encountered (DLL missing, service not running, etc.).
        /// </summary>
        public static IReadOnlyList<SdrDeviceInfo> EnumerateDevices(out string? diagnosticNote)
        {
            // The API is not safe to scan from two threads at once: one thread's
            // sdrplay_api_Close under another's sdrplay_api_GetDevices is an access
            // violation, which no catch here can stop and which takes the whole
            // app down. Each Settings page open is a scan, so two page opens that
            // overlap can do it.
            lock (_scanLock)
            {
                return EnumerateDevicesLocked(out diagnosticNote);
            }
        }

        private static IReadOnlyList<SdrDeviceInfo> EnumerateDevicesLocked(out string? diagnosticNote)
        {
            diagnosticNote = null;
            var devices = new List<SdrDeviceInfo>();
            try
            {
                int err = sdrplay_api_Open();
                if (err != 0)
                {
                    diagnosticNote =
                        $"sdrplay_api.dll loaded but sdrplay_api_Open() returned error {err}. " +
                        "This usually means the SDRplay API Service is not running. " +
                        "Open Windows Services (services.msc) and check that " +
                        "'SDRplay API Service' (or 'SDRPlayService') is started. " +
                        "Also close SDR Console or any other SDR app before scanning — " +
                        "only one application can hold the API open at a time.";
                    return devices;
                }

                try
                {
                    IntPtr deviceArray = Marshal.AllocHGlobal(DeviceStructSize * MaxDevices);
                    try
                    {
                        uint count = 0;
                        err = sdrplay_api_GetDevices(deviceArray, ref count, MaxDevices);
                        if (err != 0)
                        {
                            diagnosticNote =
                                $"sdrplay_api_GetDevices() returned error {err}. " +
                                "The device may be in use by another application.";
                        }
                        else if (count == 0)
                        {
                            diagnosticNote =
                                "SDRplay API opened successfully but found 0 devices. " +
                                "Check the RSP is plugged in to a USB port and that the " +
                                "SDRplay USB driver is installed (Device Manager should show " +
                                "'SDRplay RSP...' under 'Software Defined Radio', not under " +
                                "'Unknown devices' or with a yellow warning icon). An RSP " +
                                "already selected by another program - including this " +
                                "app's own SDR worker while it is streaming - is not listed.";
                        }
                        else
                        {
                            ReadDeviceList(deviceArray, count, devices);
                        }
                    }
                    finally { Marshal.FreeHGlobal(deviceArray); }
                }
                finally { sdrplay_api_Close(); }
            }
            catch (DllNotFoundException)
            {
                // Check whether the DLL exists somewhere we know about but isn't in PATH.
                string? found = Array.Find(KnownDllPaths(), File.Exists);
                if (found != null)
                {
                    diagnosticNote =
                        $"sdrplay_api.dll is installed at '{found}' but is not on the " +
                        $"system PATH, so the app cannot load it. Copy it to the app output " +
                        $"folder: {AppContext.BaseDirectory}";
                }
                else
                {
                    diagnosticNote =
                        "sdrplay_api.dll not found. Install the official SDRplay API from " +
                        "www.sdrplay.com/softwaredownloads/ then restart the app.";
                }
            }
            catch (Exception ex)
            {
                diagnosticNote = $"SDRplay API unexpected error: {ex.GetType().Name} — {ex.Message}";
            }

            return devices;
        }

        /// <summary>
        /// A coherent hardware configuration for one requested span.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <c>HardwareRateHz</c>, <c>BwType</c> and <c>IfType</c> are chosen
        /// <b>together</b> and must never be picked independently. The API enables
        /// its low-IF down-conversion only for specific (fsHz, bwType, ifType)
        /// triples — API spec v3.15 §3.15, "Conditions for LIF down-conversion" —
        /// and an unmatched triple raises no error. It silently falls back to
        /// zero-IF, where the tuner's own DC offset lands exactly on the tuned
        /// frequency and draws a permanent false signal down the centre of the
        /// spectrum. Colin reported that as a trace that made it impossible to
        /// tell whether there was really a signal on the frequency he was
        /// listening to. Bundling the three fields into one value is what stops a
        /// later edit reintroducing it by changing one of them alone.
        /// </para>
        /// <para>
        /// Every row of <see cref="PlanFor"/> satisfies three constraints:
        /// it matches a documented LIF triple; its analogue bandwidth is at least
        /// the achieved span, so the display is not looking through the skirts of
        /// the IF filter; and the DC offset — which sits <c>IfType</c> kHz from
        /// centre — falls outside the visible span.
        /// </para>
        /// <para>
        /// Decimation factors are powers of two throughout. The valid range of
        /// <c>decimationFactor</c> is an undocumented <c>unsigned char</c> — it
        /// appears in neither the header nor the specification. 16 and 32 were
        /// measured on an RSP1 on 2026-09-11: the API accepts both, and the
        /// spans they produce are honest (a known VFO step moved the trace
        /// 131 of an expected 131.1 bins at 31.25 kHz and 262 of 262.1 at
        /// 15.625 kHz), with no centre spike (+0.3 dB) and the frame rate
        /// unchanged at ~10/s. Nothing beyond 32 has been tried.
        /// </para>
        /// </remarks>
        internal readonly record struct TunePlan(
            double HardwareRateHz,
            int    DecimationFactor,
            int    BwType,
            int    IfType)
        {
            /// <summary>
            /// The API's own low-IF down-conversion decimates by four before
            /// <c>decimationFactor</c> is applied, so fs = 2 MHz reaches user
            /// decimation as 500 kHz and fs = 8 MHz as 2 MHz. Not with the
            /// 600 kHz filter: see <see cref="LifDecimation"/>.
            /// </summary>
            /// <remarks>
            /// Omitting this is what made every span four times narrower than it
            /// claimed. Measured against the radio on 2026-09-03 by stepping VFO A
            /// a known amount and cross-correlating the whole spectrum before and
            /// after: a +10 kHz step moved the trace 164 bins at the nominal
            /// 250 kHz span where 41 was required, and 41 bins at the nominal
            /// 1 MHz span where 10 was required. Ratio 4.004 on both, and on both
            /// IF types (450 kHz at fs = 2 MHz, 2.048 MHz at fs = 8 MHz), so the
            /// factor is a property of LIF mode rather than of any one row.
            /// </remarks>
            public const int UsualLifDecimation = 4;

            /// <summary>
            /// The low-IF decimation this row gets. Four, except with the 600 kHz
            /// filter at fs = 2 MHz, where it is two: the API keeps an output wide
            /// enough for the filter. Measured 2026-11-14 on an RSP1 and an RSP1B
            /// on the FTdx101's IF outputs. With decimationFactor 1 that row
            /// delivered 1.0 MS/s (2000 reads of 1024 samples every 2.04 s) where
            /// 500 kHz was assumed, and its 500 kHz span showed 1 MHz of signals:
            /// matched against the radio's own ACC scope, the true width was
            /// 2.000 times the labelled one. With decimationFactor 2 it delivers
            /// 504 kS/s and matches the ACC scope at 1.000.
            /// </summary>
            public int LifDecimation =>
                IfType == IF_ZERO ? 1                       // zero-IF: the API does not down-convert
                : BwType == BW_0_600 && IfType == IF_0_450 ? 2 : UsualLifDecimation;

            /// <summary>The span actually produced, after both decimations.</summary>
            public double AchievedRateHz =>
                HardwareRateHz / LifDecimation / DecimationFactor;
        }

        /// <summary>
        /// Maps a requested span onto the hardware settings that deliver it
        /// without a centre spike. See <see cref="TunePlan"/> for why these
        /// fields travel together.
        /// </summary>
        /// <remarks>
        /// The 2 MHz / 450 kHz rows run out at a 600 kHz span, because the only
        /// bandwidths the API will accept alongside a 450 kHz IF at fs = 2 MHz are
        /// 200, 300 and 600 kHz. Anything wider moves to fs = 8 MHz with a
        /// 2.048 MHz IF and the 5 MHz filter, which costs four times the USB
        /// bandwidth — around 32 MB/s per device — and is the reason the span list
        /// stops at 2 MHz rather than going wider.
        /// </remarks>
        internal static TunePlan PlanFor(double requestedRateHz, SdrTuneOverride? tune = null)
        {
            if (tune is null) return LowIfPlanFor(requestedRateHz);
            if (tune.Error() is { } error) throw new InvalidOperationException(error);
            var plan = tune.IfMode switch
            {
                "zif" => ZeroIfPlanFor(requestedRateHz),
                "lif" => LowIfPlanFor(requestedRateHz),
                _     => new TunePlan(tune.FsHz, tune.Decimation, tune.BwKHz, tune.IfKHz),
            };
            if (tune.IfMode == "lif" && plan.IfType == IF_ZERO)
                throw new InvalidOperationException($"No low-IF setting delivers {requestedRateHz:0} S/s (span above 2 MHz).");
            if (plan.AchievedRateHz < requestedRateHz)
                throw new InvalidOperationException($"These settings deliver {plan.AchievedRateHz:0} S/s; this span needs {requestedRateHz:0} S/s.");
            return plan;
        }

        /// <summary>Zero-IF rows; the only ones above 2 MHz.</summary>
        internal static TunePlan ZeroIfPlanFor(double requestedRateHz) => requestedRateHz switch
        {
            //                      fsHz      dec  bwType     ifType     → span
            <=    31_250 => new(2_000_000, 64, BW_0_200, IF_ZERO), //  31.25  kHz
            <=    62_500 => new(2_000_000, 32, BW_0_200, IF_ZERO), //  62.5   kHz
            <=   125_000 => new(2_000_000, 16, BW_0_200, IF_ZERO), // 125     kHz
            <=   250_000 => new(2_000_000,  8, BW_0_300, IF_ZERO), // 250     kHz
            <=   500_000 => new(2_000_000,  4, BW_0_600, IF_ZERO), // 500     kHz
            <= 1_000_000 => new(2_000_000,  2, BW_1_536, IF_ZERO), //   1     MHz
            <= 2_000_000 => new(2_000_000,  1, BW_5_000, IF_ZERO), //   2     MHz
            <= 6_000_000 => new(6_000_000,  1, BW_5_000, IF_ZERO), //   6     MHz (a 5 MHz span is cropped out of it)
            _            => new(10_000_000, 1, BW_8_000, IF_ZERO), //  10     MHz
        };

        private static TunePlan LowIfPlanFor(double requestedRateHz) => requestedRateHz switch
        {
            //                      fsHz      ÷   bwType     ifType     → span
            //                     (÷4 by LIF before this column applies; ÷2 with BW_0_600)
            <=    15_625 => new(2_000_000, 32, BW_0_200, IF_0_450), //  15.625 kHz
            <=    31_250 => new(2_000_000, 16, BW_0_200, IF_0_450), //  31.25  kHz
            <=    62_500 => new(2_000_000, 8, BW_0_200, IF_0_450), //   62.5 kHz
            <=   125_000 => new(2_000_000, 4, BW_0_200, IF_0_450), //  125   kHz
            <=   250_000 => new(2_000_000, 2, BW_0_300, IF_0_450), //  250   kHz
            <=   500_000 => new(2_000_000, 2, BW_0_600, IF_0_450), //  500   kHz (LIF ÷2 with this filter)
            <= 1_000_000 => new(8_000_000, 2, BW_5_000, IF_2_048), //    1   MHz

            <= 2_000_000 => new(8_000_000, 1, BW_5_000, IF_2_048), //    2   MHz

            // API v3.15 has no low-IF row above 2 MHz.
            <= 6_000_000 => new(6_000_000,  1, BW_5_000, IF_ZERO), //    6   MHz (a 5 MHz span is cropped out of it)
            _            => new(8_000_000,  1, BW_8_000, IF_ZERO), //    8   MHz
        };

        /// <inheritdoc/>
        public double ActualSampleRateHz { get; private set; }

        /// <summary>Active IF frequency in kHz (0 = zero-IF, 450 or 2048 = low-IF) after <see cref="Configure"/>.</summary>
        public int ActiveIfKHz => _plan?.IfType ?? 0;

        /// <summary>Active hardware ADC sample rate in Hz after <see cref="Configure"/>.</summary>
        public double ActiveHardwareRateHz => _plan?.HardwareRateHz ?? 0;

        /// <summary>Investigation override of the receiver settings; set before <see cref="Configure"/>.</summary>
        public SdrTuneOverride? Tune { get; set; }

        private TunePlan? _plan;
        private byte    _hwVer;
        private double  _rfHz;

        // Reported by the API's gain event; -1 until the first one.
        private volatile int _reportedGrDb = -1;
        private int     _reportedLnaGrDb;
        private double  _reportedGainDb;
        private long    _samples;          // received since _sampleClock started
        private readonly System.Diagnostics.Stopwatch _sampleClock = new();
        private string? _updateError;      // last gain update the guard could not make

        /// <inheritdoc/>
        public string? DescribeState()
        {
            if (_plan is not { } plan) return null;
            lock (_gainLock)
            {
                bool open = _rxChannelPtr != IntPtr.Zero;
                double seconds = _sampleClock.Elapsed.TotalSeconds;
                return System.Text.Json.JsonSerializer.Serialize(new
                {
                    device = Label,
                    // Settings the API took without an error.
                    accepted = new
                    {
                        fsHz       = plan.HardwareRateHz,
                        adcBits    = SdrplayLimits.AdcBits(_hwVer, plan.HardwareRateHz),
                        ifKHz      = plan.IfType,
                        bwKHz      = plan.BwType,
                        decim      = plan.DecimationFactor * plan.LifDecimation,
                        nominalHz  = plan.AchievedRateHz,
                        overridden = Tune is not null,
                        gainMode   = _gainMode.ToString().ToLowerInvariant(),
                        grDb       = _gain.GrDb,
                        lnaState   = open ? Marshal.ReadByte(_rxChannelPtr, LnaStateOffset) : 0,
                        dcEnable   = open && Marshal.ReadByte(_rxChannelPtr, DcEnableOffset) != 0,
                        iqEnable   = open && Marshal.ReadByte(_rxChannelPtr, IqEnableOffset) != 0,
                    },
                    lnaMax = SdrplayLimits.MaxLnaState(_hwVer, _rfHz),
                    // What the API reports back.
                    reported = new
                    {
                        grDb       = _reportedGrDb < 0 ? (int?)null : _reportedGrDb,
                        lnaGrDb    = _reportedGrDb < 0 ? (int?)null : _reportedLnaGrDb,
                        gainDb     = _reportedGrDb < 0 ? (double?)null : Math.Round(_reportedGainDb, 1),
                        overloaded = _overloaded,
                    },
                    // Counted here.
                    measured = new
                    {
                        rateHz  = seconds < 1 ? (double?)null : Math.Round(Interlocked.Read(ref _samples) / seconds / 100) * 100,
                        dropped = Interlocked.Read(ref _droppedFrames),
                    },
                    error = _updateError,
                });
            }
        }

        /// <inheritdoc/>
        public void Configure(long centreFrequencyHz, double sampleRateHz, int fftSize)
        {
            ObjectDisposedException.ThrowIf(_disposed, nameof(SdrplayDevice));

            _fftSize     = fftSize;
            _accumBuffer = new float[fftSize * 2];
            _accumOffset = 0;

            // The API hands samples over in bunches, as much as about 100 ms at
            // a time, so the queue must hold a quarter of a second of hops or a
            // bunch overflows it and most of it is dropped. A capacity of 4 lost
            // about a third of the samples at 500 kHz.
            _channel = NewChannel(Math.Max(4, (int)Math.Ceiling(sampleRateHz * 0.25 / fftSize)));

            // Open the API
            ThrowIfError(sdrplay_api_Open(), "sdrplay_api_Open");
            _apiOpen = true;

            // Enumerate and find our device. We support both the new
            // "sdrplay:hw<N>-<serial>" key format and the legacy serial-only one.
            var (wantHwVer, serial, tuner) = ParseKey(Key);

            IntPtr deviceArray = Marshal.AllocHGlobal(DeviceStructSize * MaxDevices);
            try
            {
                uint count = 0;
                ThrowIfError(sdrplay_api_GetDevices(deviceArray, ref count, MaxDevices), "GetDevices");

                IntPtr matchPtr = FindDevice(deviceArray, count, wantHwVer, serial);
                if (matchPtr == IntPtr.Zero)
                    throw new InvalidOperationException(
                        $"SDRplay device '{serial}'" +
                        (wantHwVer.HasValue ? $" (hwVer {wantHwVer})" : "") +
                        " not found. Check it is connected.");

                // Update Label now that we know the hardware version.
                byte hwVer = Marshal.ReadByte(matchPtr, HwVerOffset);
                _hwVer = hwVer;
                _rfHz  = centreFrequencyHz;
                Label = LabelFor(hwVer, serial, tuner);

                // Copy the struct to our own buffer before freeing the array.
                _deviceStructPtr = Marshal.AllocHGlobal(DeviceStructSize);
                for (int i = 0; i < DeviceStructSize; i++)
                    Marshal.WriteByte(_deviceStructPtr, i, Marshal.ReadByte(matchPtr, i));

                // RSPduo: GetDevices reports tuner = Tuner_Both and rspDuoMode as
                // a bitmask of the modes on offer, and the API guide (2.1.4 and
                // its example) says the application must pick one of each before
                // SelectDevice. Left as returned, which tuner (if either) ends
                // up feeding the stream is the service's choice, not ours; on
                // an RSPduo bench-reported 2026-09-16 that gave a device that
                // streamed happily but showed only noise while the IF sat on
                // the Tuner 1 socket. We only ever want one tuner, so:
                // single-tuner mode on the tuner the key names.
                if (hwVer == HwVerRspDuo)
                {
                    Marshal.WriteInt32(_deviceStructPtr, RspDuoModeOffset, RspDuoMode_Single);
                    Marshal.WriteInt32(_deviceStructPtr, TunerOffset, tuner == 2 ? Tuner_B : Tuner_A);
                    Console.Error.WriteLine(
                        $"[SdrplayDevice] RSPduo: selecting single-tuner mode on Tuner {tuner}");
                }
            }
            finally { Marshal.FreeHGlobal(deviceArray); }

            // Select the device (populates _deviceStructPtr.Dev)
            ThrowIfError(sdrplay_api_SelectDevice(_deviceStructPtr), "SelectDevice");
            _devHandle = Marshal.ReadIntPtr(_deviceStructPtr, DevHandleOffset);

            // Retrieve parameter pointers and set frequency + sample rate.
            // Tuner parameters live in rxChannelA, or rxChannelB when an RSPduo
            // is running on Tuner 2 (API guide example: "chParams = (tuner ==
            // Tuner_B) ? rxChannelB : rxChannelA").
            ThrowIfError(sdrplay_api_GetDeviceParams(_devHandle, out IntPtr deviceParamsPtr), "GetDeviceParams");

            IntPtr devParams = Marshal.ReadIntPtr(deviceParamsPtr, DevParamsOffset);
            IntPtr rxChannel = Marshal.ReadIntPtr(deviceParamsPtr, RxChannelAOffset);
            if (tuner == 2)
            {
                rxChannel = Marshal.ReadIntPtr(deviceParamsPtr, RxChannelBOffset);
                if (rxChannel == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "Tuner 2 was requested but the API returned no second channel - is this really an RSPduo?");
            }
            _devParamsPtr  = devParams;
            _rxChannelPtr  = rxChannel;
            _tunerSelect   = tuner == 2 ? Tuner_B : Tuner_A;

            // Sample rate, decimation, analogue bandwidth and IF mode — one
            // decision, because the API only enables low-IF down-conversion for
            // certain combinations of the four. See TunePlan.
            TunePlan plan = PlanFor(sampleRateHz, Tune);

            // Diagnostic escape hatch: YWC_SDR_FORCE_IF_ZERO=1 runs the
            // identical plan with the IF forced back to zero. Whether low-IF
            // down-conversion is really engaging can only be answered by
            // measuring the same radio on the same band both ways. Measured
            // 2026-08-30 at the 62.5 kHz span: centre bin +46.9 dB over the
            // noise floor forced to zero-IF, +8.4 dB with low-IF, +0.7 dB with
            // low-IF and the DC blocker. One reading alone proves nothing.
            if (Environment.GetEnvironmentVariable("YWC_SDR_FORCE_IF_ZERO") == "1")
                plan = plan with { IfType = IF_ZERO };

            // The achieved span is rarely the requested one exactly, and the
            // browser draws its frequency scale from whatever we report. Record
            // what the hardware will really produce, not what was asked for.
            ActualSampleRateHz = plan.AchievedRateHz;
            _plan = plan;

            WriteDouble(devParams, FsHzOffset, plan.HardwareRateHz);

            Marshal.WriteByte(rxChannel, DecimationEnableOffset,
                              (byte)(plan.DecimationFactor > 1 ? 1 : 0));
            Marshal.WriteByte(rxChannel, DecimationFactorOffset,
                              (byte)plan.DecimationFactor);
            // decimation.wideBandSignal = 1: filter with half-band filters before
            // each decimation stage. The API default (0) uses a simple averager,
            // which lets strong signals outside the span fold back into it. On
            // 160 m at the 1 MHz span, a 1089 kHz broadcast station 759 kHz below
            // the centre showed 46-50 dB above the floor at +241 kHz on both RSPs;
            // with half-band filters it is gone (under 2 dB). Narrower spans read
            // the same either way.
            Marshal.WriteByte(rxChannel, WideBandSignalOffset, 1);

            // Centre frequency
            WriteDouble(rxChannel, RfHzOffset, (double)centreFrequencyHz);

            // Analog bandwidth — must be set to match the sample rate.
            // Default after GetDeviceParams is 200 kHz, which rejects almost all of
            // the displayed span and leaves the spectrum showing only noise floor.
            Marshal.WriteInt32(rxChannel, BwTypeOffset, plan.BwType);

            // IF mode. Left unwritten this defaults to sdrplay_api_IF_Zero, which
            // is what put a permanent trace down the centre of the display.
            Marshal.WriteInt32(rxChannel, IfTypeOffset, plan.IfType);

            // An unmatched fsHz/bwType/ifType triple is not an error — the API
            // simply reverts to zero-IF and says nothing, and the only visible
            // symptom is the centre spike coming back. Log what we asked for so
            // that failure can be told apart from "low-IF worked and the spike
            // is coming from somewhere else".
            Console.Error.WriteLine(
                $"[SdrplayDevice] tune plan: requested={sampleRateHz:0} Hz  " +
                $"fsHz={plan.HardwareRateHz:0}  decim={plan.DecimationFactor}  " +
                $"bwType={plan.BwType}  ifType={plan.IfType}  " +
                $"achieved={plan.AchievedRateHz:0} Hz  rfHz={centreFrequencyHz}");

            // Gain — gRdB 40 (moderate IF gain reduction, safe for strong IF inputs),
            // LNAstate 0 (minimum LNA attenuation = maximum LNA sensitivity).
            // RSP1 valid ranges: gRdB 20–59, LNAstate 0–3.
            lock (_gainLock) WriteGainLocked(GainSettingsPayload.Default);

            // AGC off, so the gain stays at the fixed values above. The API's
            // default is on (50 Hz, set point -60 dBFS), and on a busy band it
            // turns the gain down for the strong stations and loses weak ones.
            // Measured 2026-11-14 on the FTdx101's IF outputs, interleaved A/B,
            // same build, two rounds each: on the 31 m broadcast band at a 20 kHz
            // span the RSP1B found 19% and 18% of the weak signals with AGC on,
            // against 46% and 55% with it off (at 5% false alarms). On 20 m at
            // 20 kHz, the control, it made no difference (87/82% on, 83/89% off).
            // With the gain fixed, a strong signal can overload the ADC. On
            // 160 m at the 1 MHz span at night, medium-wave stations in the span
            // made the RSP1 show a false 46 dB signal at 1389 kHz with AGC off,
            // and none with it on (same evening, interleaved). So the overload
            // guard (EventCallback, OverloadGainPolicy) backs the gain off only
            // while the API reports an overload, not whenever the band is busy,
            // and gives it back after a quiet spell. With the guard the false
            // signal was 8-10 dB, as with AGC on. The reduction costs no
            // sensitivity: after the guard raised gRdB from 40 to 55 (RSP1)
            // and 46 (RSP1B), the 20 m floor fell 14.6 and 5.8 dB, the same as
            // the gain, so the radio's IF noise still sets the floor.
        }


        private const int UpdateCtrlAgc     = 0x01000000;  // sdrplay_api_Update_Ctrl_Agc
        private const int AgcDisabled       = 0;           // sdrplay_api_AGC_DISABLE
        private const int Agc50Hz           = 2;           // sdrplay_api_AGC_50HZ (the API default)

        private GainMode _gainMode = GainMode.Guard;       // guarded by _gainLock

        /// <inheritdoc/>
        public string? ApplyGain(GainSettingsPayload gain)
        {
            if (_disposed || _rxChannelPtr == IntPtr.Zero) return "The SDR is not open.";
            if (!gain.IsValid) return "Gain values out of range.";
            int lnaMax = SdrplayLimits.MaxLnaState(_hwVer, _rfHz);
            if (gain.LnaState > lnaMax)
                return $"LNA state {gain.LnaState} does not exist on this receiver at {_rfHz / 1e6:0.###} MHz (0 to {lnaMax}).";
            int err = 0;
            lock (_gainLock)
            {
                var previous = new GainSettingsPayload(_gainMode, _gain.BaseGrDb, Marshal.ReadByte(_rxChannelPtr, LnaStateOffset));
                WriteGainLocked(gain);
                if (_streaming) err = sdrplay_api_Update(_devHandle, _tunerSelect, UpdateTunerGr | UpdateCtrlAgc, UpdateExt1None);
                if (err != 0) WriteGainLocked(previous);   // keep the parameters what the device runs
                else _updateError = null;
            }
            Console.Error.WriteLine(
                $"[SdrplayDevice] {Label}: gain {gain.Mode} gRdB={gain.GrDb} LNAstate={gain.LnaState}" +
                (err != 0 ? $" refused (error {err})" : ""));
            return err == 0 ? null : $"The SDRplay API refused the gain settings (error {err}).";
        }

        // Caller holds _gainLock. LNAstate is one byte; the next byte (syncUpdate) must stay 0.
        private void WriteGainLocked(GainSettingsPayload gain)
        {
            _gainMode = gain.Mode;
            _gain.Reset(gain.GrDb);
            Marshal.WriteInt32(_rxChannelPtr, GrDbOffset, gain.GrDb);
            Marshal.WriteByte(_rxChannelPtr, LnaStateOffset, (byte)gain.LnaState);
            Marshal.WriteInt32(_rxChannelPtr, AgcSetPointOffset, SdrplayLimits.AgcSetPointDbfs(_plan?.HardwareRateHz ?? 0));
            Marshal.WriteInt32(_rxChannelPtr, AgcEnableOffset, gain.Mode == GainMode.Agc ? Agc50Hz : AgcDisabled);
        }

        /// <inheritdoc/>
        public string? ApplyCorrection(CorrectionSettingsPayload c)
        {
            if (_disposed || _rxChannelPtr == IntPtr.Zero) return "The SDR is not open.";
            if (!c.IsValid) return "Correction values out of range.";
            int err = 0;
            lock (_gainLock)
            {
                var previous = (Marshal.ReadByte(_rxChannelPtr, DcEnableOffset), Marshal.ReadByte(_rxChannelPtr, IqEnableOffset),
                                Marshal.ReadByte(_rxChannelPtr, DcCalOffset));
                Write((c.DcEnable ? (byte)1 : (byte)0, c.IqEnable ? (byte)1 : (byte)0, (byte)c.DcCal));
                if (_streaming)
                    err = sdrplay_api_Update(_devHandle, _tunerSelect, UpdateTunerDcOffset | UpdateCtrlDcIq, UpdateExt1None);
                if (err != 0) Write(previous);
            }
            Console.Error.WriteLine(
                $"[SdrplayDevice] {Label}: correction DCenable={(c.DcEnable ? 1 : 0)} IQenable={(c.IqEnable ? 1 : 0)} dcCal={c.DcCal}" +
                (err != 0 ? $" refused (error {err})" : ""));
            return err == 0 ? null : $"The SDRplay API refused the correction settings (error {err}).";

            void Write((byte Dc, byte Iq, byte Cal) v)
            {
                Marshal.WriteByte(_rxChannelPtr, DcEnableOffset, v.Dc);
                Marshal.WriteByte(_rxChannelPtr, IqEnableOffset, v.Iq);
                Marshal.WriteByte(_rxChannelPtr, DcCalOffset, v.Cal);
            }
        }

        /// <inheritdoc/>
        public void StartStreaming()
        {
            ObjectDisposedException.ThrowIf(_disposed, nameof(SdrplayDevice));
            if (_streaming) return;

            // Pin 'this' so the native callback can recover the instance.
            _selfHandle = GCHandle.Alloc(this);

            // Create delegates and keep references alive on the instance.
            _streamDelegate = new StreamCallbackDelegate(StreamACallback);
            _eventDelegate  = new EventCallbackDelegate(EventCallback);

            // Build the unmanaged CallbackFnsT struct: [StreamA, StreamB, Event]
            _callbackFnsPtr = Marshal.AllocHGlobal(CallbackFnsSize);
            Marshal.WriteIntPtr(_callbackFnsPtr, 0,  Marshal.GetFunctionPointerForDelegate(_streamDelegate));
            Marshal.WriteIntPtr(_callbackFnsPtr, 8,  Marshal.GetFunctionPointerForDelegate(_streamDelegate));
            Marshal.WriteIntPtr(_callbackFnsPtr, 16, Marshal.GetFunctionPointerForDelegate(_eventDelegate));

            int initErr = sdrplay_api_Init(
                _devHandle,
                _callbackFnsPtr,
                GCHandle.ToIntPtr(_selfHandle));
            if (initErr != 0)
                throw new InvalidOperationException(
                    $"sdrplay_api: sdrplay_api_Init returned error code {initErr}" +
                    ReadLastErrorDetail(_deviceStructPtr));

            // Read the tuner settings back out of the API's own structures now
            // that Init has run. Init returning success does not mean it used
            // what we asked for: an unmatched fsHz/bwType/ifType triple leaves
            // the device in zero-IF and reports nothing. If these read back
            // changed, the API overrode us; if they read back as asked but the
            // centre spike is still there, the device accepted the settings and
            // did not act on them.
            Console.Error.WriteLine(
                "[SdrplayDevice] after Init: " +
                $"fsHz={ReadDouble(_devParamsPtr, FsHzOffset):0}  " +
                $"bwType={Marshal.ReadInt32(_rxChannelPtr, BwTypeOffset)}  " +
                $"ifType={Marshal.ReadInt32(_rxChannelPtr, IfTypeOffset)}  " +
                $"loMode={Marshal.ReadInt32(_rxChannelPtr, LoModeOffset)}  " +
                $"rfHz={ReadDouble(_rxChannelPtr, RfHzOffset):0}  " +
                $"decEnable={Marshal.ReadByte(_rxChannelPtr, DecimationEnableOffset)}  " +
                $"decFactor={Marshal.ReadByte(_rxChannelPtr, DecimationFactorOffset)}  " +
                $"wideBand={Marshal.ReadByte(_rxChannelPtr, WideBandSignalOffset)}  " +
                $"DCenable={Marshal.ReadByte(_rxChannelPtr, DcEnableOffset)}  " +
                $"IQenable={Marshal.ReadByte(_rxChannelPtr, IqEnableOffset)}  " +
                $"agc={Marshal.ReadInt32(_rxChannelPtr, AgcEnableOffset)}  " +
                $"setPoint={Marshal.ReadInt32(_rxChannelPtr, AgcSetPointOffset)}  " +
                $"gRdB={Marshal.ReadInt32(_rxChannelPtr, GrDbOffset)}");

            _streaming = true;
            _recoveryTimer = new System.Threading.Timer(_ => OnRecoveryTick(), null, RecoveryTickMs, RecoveryTickMs);
        }

        /// <inheritdoc/>
        public async ValueTask<bool> TryReadIqFrameAsync(
            float[] buffer, int timeoutMs, CancellationToken ct = default)
        {
            // Fast path: skips the linked token source and timer.
            if (_channel.Reader.TryRead(out var ready))
            {
                CopyAndRecycle(ready, buffer);
                return true;
            }
            using var linkedCts =
                CancellationTokenSource.CreateLinkedTokenSource(ct);
            linkedCts.CancelAfter(timeoutMs);
            try
            {
                var frame = await _channel.Reader.ReadAsync(linkedCts.Token).ConfigureAwait(false);
                CopyAndRecycle(frame, buffer);
                return true;
            }
            catch (OperationCanceledException) { return false; }
            catch (ChannelClosedException)     { return false; }
        }

        private void CopyAndRecycle(float[] frame, float[] buffer)
        {
            Array.Copy(frame, buffer, Math.Min(frame.Length, buffer.Length));
            _pool.Enqueue(frame);
        }

        /// <inheritdoc/>
        public void Stop()
        {
            if (!_streaming) return;
            long dropped = Interlocked.Read(ref _droppedFrames);
            if (dropped > 0)
                Console.Error.WriteLine($"[SdrplayDevice] {Label}: {dropped} frames dropped (the reader was too slow)");
            _streaming = false;
            _recoveryTimer?.Dispose();
            _recoveryTimer = null;

            try { sdrplay_api_Uninit(_devHandle); }
            catch { /* ignore errors during stop */ }

            if (_callbackFnsPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_callbackFnsPtr);
                _callbackFnsPtr = IntPtr.Zero;
            }

            if (_selfHandle.IsAllocated)
                _selfHandle.Free();

            // Release delegate references so the GC can collect them.
            _streamDelegate = null;
            _eventDelegate  = null;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            Stop();

            if (_devHandle != IntPtr.Zero)
            {
                try { sdrplay_api_ReleaseDevice(_deviceStructPtr); } catch { }
                _devHandle = IntPtr.Zero;
            }

            if (_deviceStructPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_deviceStructPtr);
                _deviceStructPtr = IntPtr.Zero;
            }

            if (_apiOpen)
            {
                try { sdrplay_api_Close(); } catch { }
                _apiOpen = false;
            }

            _channel.Writer.TryComplete();
        }

        // ── Native callbacks ─────────────────────────────────────────────────────

        private void StreamACallback(
            IntPtr xi, IntPtr xq,
            IntPtr _streamCbParams,
            uint numSamples, uint reset,
            IntPtr _cbContext)
        {
            if (!_sampleClock.IsRunning) _sampleClock.Start();   // the first block only starts the clock
            else Interlocked.Add(ref _samples, numSamples);

            if (reset != 0)
            {
                _accumOffset = 0;
                return;
            }

            float[] accum = _accumBuffer;
            int fftSize   = _fftSize;
            if (accum.Length == 0 || fftSize <= 0) return;

            int srcIdx    = 0;
            int available = (int)numSamples;

            while (srcIdx < available)
            {
                int space  = fftSize - _accumOffset;
                int toCopy = Math.Min(available - srcIdx, space);

                // Bulk copy: per-sample Marshal.ReadInt16 is too slow at 10 MS/s.
                var si = _iBuf; var sq = _qBuf;
                if (si.Length < toCopy) _iBuf = si = new short[toCopy];
                if (sq.Length < toCopy) _qBuf = sq = new short[toCopy];
                Marshal.Copy(xi + srcIdx * 2, si, 0, toCopy);
                Marshal.Copy(xq + srcIdx * 2, sq, 0, toCopy);
                int o = _accumOffset * 2;
                for (int i = 0; i < toCopy; i++)
                {
                    accum[o++] = si[i] / 32768f;
                    accum[o++] = sq[i] / 32768f;
                }

                _accumOffset += toCopy;
                srcIdx       += toCopy;

                if (_accumOffset >= fftSize)
                {
                    if (!_pool.TryDequeue(out var frame) || frame.Length != fftSize * 2)
                        frame = new float[fftSize * 2];
                    Array.Copy(accum, frame, fftSize * 2);
                    _channel.Writer.TryWrite(frame);
                    _accumOffset = 0;
                }
            }
        }

        private void EventCallback(
            int eventId, int _tuner, IntPtr eventParams, IntPtr _cbContext)
        {
            if (eventParams == IntPtr.Zero) return;
            if (eventId == EventGainChange)   // sdrplay_api_GainCbParamT: gRdB, lnaGRdB, currGain
            {
                _reportedLnaGrDb = Marshal.ReadInt32(eventParams, 4);
                _reportedGainDb  = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(eventParams, 8));
                _reportedGrDb    = Marshal.ReadInt32(eventParams, 0);
                return;
            }
            if (eventId != EventPowerOverloadChange || !_streaming) return;
            int change = Marshal.ReadInt32(eventParams); // powerOverloadParams.powerOverloadChangeType
            // The API sends no further overload events until this one is acknowledged.
            // The API's own example acknowledges from inside the event callback.
            // The gain change is queued to the thread pool rather than made here.
            sdrplay_api_Update(_devHandle, _tunerSelect, UpdateCtrlOverloadMsgAck, UpdateExt1None);
            _overloaded = change == OverloadDetected;
            if (_overloaded)
            {
                if (Interlocked.Exchange(ref _guardRunning, 1) == 0)
                    ThreadPool.QueueUserWorkItem(_ => OnPowerOverload());
            }
            else
                Console.Error.WriteLine($"[SdrplayDevice] {Label}: overload cleared at gRdB={CurrentGrDb()}");
        }

        private int CurrentGrDb() { lock (_gainLock) return _gain.GrDb; }

        /// <summary>
        /// The ADC reported an overload. The API reports it once and then
        /// reports Corrected when it clears, so keep raising the gain
        /// reduction (see <see cref="OverloadGainPolicy"/>), waiting
        /// <see cref="OverloadSettleMs"/> after each step, until it clears or
        /// reaches the maximum.
        /// </summary>
        private void OnPowerOverload()
        {
            bool atMax;
            do
            {
                try { atMax = StepWhileOverloaded(); }
                finally { Volatile.Write(ref _guardRunning, 0); }
            }
            // An overload reported just as the loop ended found it still
            // marked running and queued nothing, so look again.
            while (!atMax && _overloaded && _streaming
                   && Interlocked.Exchange(ref _guardRunning, 1) == 0);
        }

        /// <returns>true if the gain reduction is at the maximum.</returns>
        private bool StepWhileOverloaded()
        {
            while (_overloaded && _streaming)
            {
                lock (_gainLock)
                {
                    if (_gainMode != GainMode.Guard) return true;
                    if (_gain.OnOverload(DateTime.UtcNow) is not int next)
                    {
                        Console.Error.WriteLine($"[SdrplayDevice] {Label}: overload, gain reduction already at the maximum gRdB={_gain.GrDb}");
                        return true;
                    }
                    SetGrDb(next, "overload: gain reduction raised");
                }
                Thread.Sleep(OverloadSettleMs);
            }
            return false;
        }

        /// <summary>After a quiet spell, give back the gain the guard took.</summary>
        private void OnRecoveryTick()
        {
            if (!_streaming || Volatile.Read(ref _guardRunning) != 0) return;
            lock (_gainLock)
                if (_gain.OnTick(DateTime.UtcNow, _overloaded) is int next)
                    SetGrDb(next, "no overload for a while: gain reduction lowered");
        }

        // Called with _gainLock held, so the guard and the recovery timer
        // can't write the gain out of order.
        private void SetGrDb(int grDb, string why)
        {
            if (!_streaming || _rxChannelPtr == IntPtr.Zero) return;
            Marshal.WriteInt32(_rxChannelPtr, GrDbOffset, grDb);
            int err = sdrplay_api_Update(_devHandle, _tunerSelect, UpdateTunerGr, UpdateExt1None);
            _updateError = err == 0 ? null : $"The overload guard could not set GR {grDb} dB (error {err}).";
            Console.Error.WriteLine($"[SdrplayDevice] {Label}: {why} to gRdB={grDb}" + (err != 0 ? $" (update error {err})" : ""));
        }

        // ── Static helpers ────────────────────────────────────────────────────────

        private static void ReadDeviceList(IntPtr deviceArray, uint count, List<SdrDeviceInfo> list)
        {
            for (uint i = 0; i < count; i++)
            {
                IntPtr ptr    = deviceArray + (int)(i * DeviceStructSize);
                string serial = Marshal.PtrToStringAnsi(ptr) ?? $"device{i}";
                byte   hwVer  = Marshal.ReadByte(ptr, HwVerOffset);

                // Key format includes hwVer so two devices that happen to share a
                // serial (notably an RSP1 with the factory-default "0000000001"
                // placeholder, alongside an RSP1B with a real serial) remain
                // distinguishable. See USER_MANUAL FAQ "Why does my RSP1 show
                // serial 0000000001?" for the background.
                string baseKey = $"{KeyPrefix}hw{hwVer}-{serial}";

                // An RSPduo is one box with two antenna sockets, so it is listed
                // twice - once per tuner - and the operator picks the socket the
                // IF is plugged into. Tuner 1 keeps the plain key so a setting
                // saved before this existed still means Tuner 1.
                if (hwVer == HwVerRspDuo)
                {
                    list.Add(new SdrDeviceInfo(baseKey,                   LabelFor(hwVer, serial, 1), "sdrplay"));
                    list.Add(new SdrDeviceInfo(baseKey + Tuner2KeySuffix, LabelFor(hwVer, serial, 2), "sdrplay"));
                    continue;
                }

                list.Add(new SdrDeviceInfo(
                    Key:    baseKey,
                    Label:  LabelFor(hwVer, serial, 1),
                    Driver: "sdrplay"));
            }
        }

        /// <summary>
        /// Find a device in the enumeration by hwVer+serial (preferred) or by
        /// serial alone (legacy keys). Falls back to serial-only if no hwVer
        /// match is found — keeps v2.2.x-saved keys working until the next save
        /// migrates them to the new format.
        /// </summary>
        private static IntPtr FindDevice(IntPtr deviceArray, uint count, byte? wantHwVer, string serial)
        {
            IntPtr serialOnlyMatch = IntPtr.Zero;
            for (uint i = 0; i < count; i++)
            {
                IntPtr ptr       = deviceArray + (int)(i * DeviceStructSize);
                string devSerial = Marshal.PtrToStringAnsi(ptr) ?? string.Empty;
                if (!string.Equals(devSerial, serial, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (wantHwVer.HasValue)
                {
                    byte devHwVer = Marshal.ReadByte(ptr, HwVerOffset);
                    if (devHwVer == wantHwVer.Value)
                        return ptr;
                }
                else
                {
                    // Legacy key — first serial match wins.
                    return ptr;
                }
                // Remember a serial-only match in case no hwVer match is found.
                if (serialOnlyMatch == IntPtr.Zero) serialOnlyMatch = ptr;
            }
            return serialOnlyMatch;
        }

        // hwVer codes per the official SDRplay API header
        // (C:\Program Files\SDRplay\API\inc\sdrplay_api.h):
        //   SDRPLAY_RSP1_ID    = 1
        //   SDRPLAY_RSP2_ID    = 2
        //   SDRPLAY_RSPduo_ID  = 3
        //   SDRPLAY_RSPdx_ID   = 4
        //   SDRPLAY_RSP1B_ID   = 6
        //   SDRPLAY_RSPdxR2_ID = 7
        //   SDRPLAY_RSP1A_ID   = 255   (deliberately out-of-sequence)
        // The previous table was shifted by one slot at codes 3-5 and was
        // missing 255, so RSPdx devices were labelled "RSPduo" (Issue #10)
        // and RSP1A devices showed as "RSP (hwVer=255)".
        /// <summary>
        /// "SDRplay RSP1B (2405242660)", or for an RSPduo
        /// "SDRplay RSPduo (2234077E34) - Tuner 1" / "- Tuner 2".
        /// </summary>
        private static string LabelFor(byte hwVer, string serial, int tuner)
        {
            string label = $"SDRplay {HwVerToModel(hwVer)} ({serial})";
            return hwVer == HwVerRspDuo ? $"{label} \u2014 Tuner {tuner}" : label;
        }

        private static string HwVerToModel(byte hwVer) => hwVer switch
        {
            1   => "RSP1",
            2   => "RSP2",
            3   => "RSPduo",
            4   => "RSPdx",
            6   => "RSP1B",
            7   => "RSPdx R2",
            255 => "RSP1A",
            _   => $"RSP (hwVer={hwVer})"
        };

        /// <summary>
        /// Produces a human-readable label for an SDRplay key WITHOUT going
        /// through the API. Used by SdrController to label devices that
        /// workers are currently holding (and which therefore can't be
        /// re-enumerated until the worker releases them).
        /// Accepts both "sdrplay:&lt;serial&gt;" (legacy) and
        /// "sdrplay:hw&lt;N&gt;-&lt;serial&gt;" (v2.3.0+) formats.
        /// </summary>
        public static string LabelForKey(string key)
        {
            if (string.IsNullOrEmpty(key) || !key.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase))
                return key;
            var (hw, serial, tuner) = ParseKey(key);
            if (hw.HasValue)
                return LabelFor(hw.Value, serial, tuner);
            // Legacy format: "sdrplay:<serial>" - model unknown without enumeration.
            return $"SDRplay ({serial})";
        }

        /// <summary>
        /// For an RSPduo key, the key of its other tuner; null for anything
        /// else. When one tuner is streaming the SDRplay API hides the whole
        /// box from GetDevices, so the scan uses this to keep the other
        /// tuner in the list (#165).
        /// </summary>
        public static string? OtherRspDuoTunerKey(string key)
        {
            if (string.IsNullOrEmpty(key) || !key.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase))
                return null;
            var (hw, serial, tuner) = ParseKey(key);
            if (hw != HwVerRspDuo)
                return null;
            string baseKey = $"{KeyPrefix}hw{hw}-{serial}";
            return tuner == 2 ? baseKey : baseKey + Tuner2KeySuffix;
        }

        private static void WriteDouble(IntPtr ptr, int offset, double value)
        {
            Marshal.WriteInt64(ptr, offset, BitConverter.DoubleToInt64Bits(value));
        }

        private static double ReadDouble(IntPtr ptr, int offset)
        {
            return BitConverter.Int64BitsToDouble(Marshal.ReadInt64(ptr, offset));
        }

        private static void ThrowIfError(int err, string operation)
        {
            if (err != 0)
                throw new InvalidOperationException(
                    $"sdrplay_api: {operation} returned error code {err}");
        }

        // Reads fields from sdrplay_api_ErrorInfoT: file[256]@0, function[256]@256, line(int)@512, message[1024]@516
        private static string ReadLastErrorDetail(IntPtr deviceStructPtr)
        {
            try
            {
                IntPtr info = sdrplay_api_GetLastError(deviceStructPtr);
                if (info == IntPtr.Zero) return " [GetLastError=null]";
                string? file    = Marshal.PtrToStringAnsi(info + 0);
                string? func    = Marshal.PtrToStringAnsi(info + 256);
                int     line    = Marshal.ReadInt32(info + 512);
                string? message = Marshal.PtrToStringAnsi(info + 516);
                return $" [{func}:{line} {message} ({file})]";
            }
            catch (Exception ex) { return $" [GetLastError threw {ex.GetType().Name}]"; }
        }
    }
}
