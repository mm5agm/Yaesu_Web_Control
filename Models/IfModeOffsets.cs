namespace Yaesu_Web_Control.Models
{
    /// <summary>
    /// Per-mode overrides, in Hz, for where the dial sits relative to the IF OUT
    /// frequency on a radio whose offsets are set by the operator rather than
    /// measured into the code (the FT-991A on its 69.450 MHz tap). The value is
    /// the same quantity as <c>YaesuIfOutOffset.LoSlideHz</c>: the dial appears
    /// at IF OUT + value in the SDR stream. Null means "use the built-in default
    /// for this mode" (see <c>YaesuIfOutOffset.Default991A</c>).
    /// </summary>
    public sealed class IfModeOffsets
    {
        public int? Lsb   { get; set; }
        public int? Usb   { get; set; }
        public int? DataL { get; set; }
        public int? DataU { get; set; }
        public int? RttyL { get; set; }
        public int? RttyU { get; set; }
        public int? CwL   { get; set; }
        public int? CwU   { get; set; }
        public int? Am    { get; set; }
        public int? Fm    { get; set; }

        /// <summary>The override for a radio mode string, or null when none is set.</summary>
        public int? For(string? mode) => (mode ?? "").ToUpperInvariant() switch
        {
            "LSB"    => Lsb,
            "USB"    => Usb,
            "DATA-L" => DataL,
            "DATA-U" => DataU,
            "RTTY-L" => RttyL,
            "RTTY-U" => RttyU,
            "CW-L"   => CwL,
            "CW-U"   => CwU,
            var m when m.StartsWith("AM", System.StringComparison.Ordinal) => Am,
            var m when m.StartsWith("FM", System.StringComparison.Ordinal) || m == "DATA-FM" => Fm,
            _        => null,
        };

        /// <summary>Clamp every value to a sane range so a typo cannot throw the axis off the screen.</summary>
        public void Clamp()
        {
            Lsb = C(Lsb); Usb = C(Usb); DataL = C(DataL); DataU = C(DataU);
            RttyL = C(RttyL); RttyU = C(RttyU); CwL = C(CwL); CwU = C(CwU);
            Am = C(Am); Fm = C(Fm);
        }

        private static int? C(int? v) => v is int i ? System.Math.Clamp(i, -10_000, 10_000) : null;

        public bool SameAs(IfModeOffsets? o) =>
            o is not null && Lsb == o.Lsb && Usb == o.Usb && DataL == o.DataL && DataU == o.DataU
            && RttyL == o.RttyL && RttyU == o.RttyU && CwL == o.CwL && CwU == o.CwU
            && Am == o.Am && Fm == o.Fm;

        public IfModeOffsets Copy() => (IfModeOffsets)MemberwiseClone();
    }
}
