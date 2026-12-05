using System.Text.RegularExpressions;
using Xunit;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// YaesuIfOutOffset is a port of loSlideHz in wwwroot/js/sdr/if-out-offset.js.
    /// The browser uses the JavaScript to label the axis; the worker's crop
    /// window is centred by the C#. If the two disagree, a signal is drawn
    /// away from where it is by exactly the difference, and nothing else
    /// notices. These tests hold them together.
    /// </summary>
    public class YaesuIfOutOffsetTests
    {
        // ---- the constants are the JavaScript's ----------------------------

        [Theory]
        [InlineData("SSB_CARRIER_POINT_HZ_101", YaesuIfOutOffset.SsbCarrierPointHz101)]
        [InlineData("RTTY_CENTRE_HZ_101", YaesuIfOutOffset.RttyCentreHz101)]
        [InlineData("CW_MAX_SLIDE_WIDTH_HZ_101", YaesuIfOutOffset.CwMaxSlideWidthHz101)]
        [InlineData("SSB_CARRIER_POINT_HZ_991", YaesuIfOutOffset.SsbCarrierPointHz991)]
        [InlineData("RTTY_SHIFT_DEFAULT_HZ_991", YaesuIfOutOffset.RttyShiftDefaultHz991)]
        [InlineData("IF_TAP_WINDOW_HZ_991", YaesuIfOutOffset.IfTapWindowHz991)]
        public void The_constants_match_the_browser_copy(string name, int expected)
        {
            Assert.Equal(expected, ParseConstant(File.ReadAllText(LocateJavaScript()), name));
        }

        // ---- the formula, on points measured 2026-09-24 (#172) -------------
        // Measured with the receiver's audio as ground truth: the 810 kHz
        // carrier heard at a known tone, then located in the SDR stream.

        [Theory]
        [InlineData("USB",    2800, 700,    0,  1500)]   // every width 1100..4000 gave 1497
        [InlineData("USB",    1100, 700,    0,  1500)]
        [InlineData("LSB",    2800, 700,    0, -1500)]   // #172: was +1150, drawing LSB 2.6 kHz right of the dial
        [InlineData("USB",    3200, 700,  500,  2000)]   // IF shift adds...
        [InlineData("LSB",    3200, 700, -500, -1000)]   // ...and in LSB it subtracts
        [InlineData("DATA-U", 1500, 700,    0,  1500)]
        [InlineData("DATA-L", 1500, 700,    0, -1500)]   // VK2RT's #178 shot: a DATA-L signal drawn on the dial
        [InlineData("CW-U",   1200, 700,    0,   250)]
        [InlineData("CW-L",   2400, 700,    0,  -850)]   // measured -849: the mirror of CW-U
        [InlineData("CW-L",   2400, 700,  300, -1150)]
        [InlineData("CW-U",    500, 700,    0,     0)]   // narrower than the pitch: no slide
        [InlineData("CW-U",   4000, 700,    0,  1150)]   // stops growing at 3000: 3000..4000 all gave 1149
        [InlineData("RTTY-L", 1200, 700,    0,   -85)]
        [InlineData("RTTY-L", 1200, 700,  300,  -385)]
        [InlineData("RTTY-U", 1200, 700,  300,   215)]
        [InlineData("AM",     9000, 700,  300,     0)]   // the shift does nothing in AM
        [InlineData("FM",     null, 700,    0,     0)]
        public void LO_slide_follows_mode_sideband_width_shift_and_pitch(string mode, int? widthHz, int pitchHz, int shiftHz, int expected)
        {
            Assert.Equal(expected, YaesuIfOutOffset.LoSlideHz("FTdx101MP", mode, widthHz, shiftHz, pitchHz));
        }

        [Theory]
        [InlineData("DATA-L", 1000,   0, -1000)]   // measured -1003 with DATA SHIFT 1000, 2026-09-24
        [InlineData("DATA-U", 1000,   0,  1000)]   // measured +997
        [InlineData("DATA-U", 1000, 500,  1500)]   // IF shift still adds
        [InlineData("DATA-L", 1500,   0, -1500)]   // the menu default: as before
        [InlineData("LSB",    1000,   0, -1500)]   // SSB ignores DATA SHIFT
        [InlineData("USB",    1000,   0,  1500)]
        public void DATA_slide_follows_the_DATA_SHIFT_menu(string mode, int dataShiftHz, int shiftHz, int expected)
        {
            Assert.Equal(expected, YaesuIfOutOffset.LoSlideHz("FTdx101MP", mode, 2400, shiftHz, 700, dataShiftHz));
            Assert.Equal(9_005_000 + expected,
                YaesuIfOutOffset.DialIfHz("FTdx101MP", "A", mode, "13", shiftHz, 40, dataShiftHz));
        }

        [Theory]
        [InlineData("DATA-L", 1500,   0, 9_005_000)]   // the filter centre, which the radio holds at IF OUT
        [InlineData("DATA-U", 1000, 300, 9_005_000)]   // whatever DATA SHIFT and IF shift say
        [InlineData("USB",    1500,   0, 9_006_500)]   // every other mode: the dial, as DialIfHz
        [InlineData("CW-U",   1500,   0, 9_005_250)]
        public void The_view_is_the_filter_centre_in_DATA_modes_and_the_dial_otherwise(string mode, int dataShiftHz, int shiftHz, long expected)
        {
            Assert.Equal(expected, YaesuIfOutOffset.ViewIfHz("FTdx101MP", "A", mode, "13", shiftHz, 40, dataShiftHz));
            Assert.Null(YaesuIfOutOffset.ViewIfHz("FTdx10", "A", mode, "13", shiftHz, 40, dataShiftHz));
        }

        [Fact]
        public void An_unmeasured_model_gets_no_slide()
        {
            Assert.Equal(0, YaesuIfOutOffset.LoSlideHz("FTdx10", "CW-U", 3000, 0, 700));
            Assert.Null(YaesuIfOutOffset.DialIfHz("FTdx10", "A", "CW-U", "18", 0, 40));
        }

        [Fact]
        public void The_dial_IF_is_IF_OUT_plus_the_slide_from_raw_CAT_codes()
        {
            // SH code 13 in CW on the '101 is 1200 Hz; KP code 40 is 700 Hz.
            Assert.Equal(9_005_000 + 250, YaesuIfOutOffset.DialIfHz("FTdx101MP", "A", "CW-U", "13", 0, 40));
            Assert.Equal(8_900_000 + 250, YaesuIfOutOffset.DialIfHz("FTdx101MP", "B", "CW-U", "13", 0, 40));
            Assert.Equal(9_005_000 - 250, YaesuIfOutOffset.DialIfHz("FTdx101MP", "A", "CW-L", "13", 0, 40));
            // Code 0 is the radio's default width and resolves to no known width — no width term.
            Assert.Equal(9_005_000, YaesuIfOutOffset.DialIfHz("FTdx101MP", "A", "CW-U", "0", 0, 40));
        }

        // ---- FT-991A on the 69.450 MHz tap (owner-measured) ----------------

        [Fact]
        public void The_991A_IF_OUT_is_69_450_MHz_in_both_copies()
        {
            Assert.Equal(69_450_000, RadioCapabilities.SdrIfOutHz("FT-991A", "A"));
            Assert.Equal(69_445_000, RadioCapabilities.DefaultSdrCentreHz("FT-991A", "A"));
            Assert.Matches(@"'FT-991A'\s*:\s*\{\s*A:\s*69_450_000\s*\}", File.ReadAllText(LocateJavaScript()));
        }

        // Pitch code 40 = 700 Hz (300 + 40 * 10).
        [Theory]
        [InlineData("LSB",    -1500)]   // a signal at the dial appears below IF OUT in LSB...
        [InlineData("USB",     1500)]   // ...and above it in USB, as on the FTdx101.
        [InlineData("DATA-L",     0)]   // on the dial with menu 064 = 0, whatever 063 and 065 say
        [InlineData("DATA-U",     0)]
        [InlineData("RTTY-L",   -85)]   // 170 Hz shift, both sidebands
        [InlineData("RTTY-U",   -85)]
        [InlineData("CW-L",       0)]   // on the dial whatever menu 059 says
        [InlineData("CW-U",       0)]
        [InlineData("AM",         0)]
        [InlineData("FM",         0)]
        public void The_991A_defaults_ignore_width_and_pitch(string mode, int expected)
        {
            foreach (var (width, code, pitch) in new[] { (2400, "0", 700), (500, "10", 300), (3000, "17", 1050) })
            {
                Assert.Equal(expected, YaesuIfOutOffset.LoSlideHz("FT-991A", mode, width, 0, pitch));
                Assert.Equal(69_450_000 + expected, YaesuIfOutOffset.DialIfHz("FT-991A", "A", mode, code, 0, (pitch - 300) / 10));
            }
        }

        // The 991A's IF SHIFT moves the carrier 1:1 in the sideband's direction in
        // SSB, CW, DATA and RTTY and not at all in AM and FM (recorded on the 5 MHz
        // BPM carrier on 2026-12-06 at +-500 and +-600 Hz, at every IF width).
        [Theory]
        [InlineData("USB",      600,  2100)]
        [InlineData("USB",     -600,   900)]
        [InlineData("LSB",      600, -2100)]
        [InlineData("LSB",     -600,  -900)]
        [InlineData("CW-U",     500,   500)]
        [InlineData("CW-L",     500,  -500)]
        [InlineData("DATA-U",   500,   500)]
        [InlineData("DATA-L",   500,  -500)]
        [InlineData("RTTY-U",   500,   415)]
        [InlineData("RTTY-L",   500,  -585)]
        [InlineData("AM",       500,     0)]
        [InlineData("FM",       500,     0)]
        [InlineData("DATA-FM",  500,     0)]
        [InlineData("C4FM",     500,     0)]
        public void The_991A_IF_shift_moves_the_dial_with_the_sideband(string mode, int shift, int expected)
        {
            Assert.Equal(expected, YaesuIfOutOffset.LoSlideHz("FT-991A", mode, 2400, shift, 700));
            Assert.Equal(69_450_000 + expected, YaesuIfOutOffset.DialIfHz("FT-991A", "A", mode, "0", shift, 40));
        }

        [Fact]
        public void The_991A_IF_shift_adds_to_a_Settings_value()
        {
            var o = new Yaesu_Web_Control.Models.IfModeOffsets { DataU = 1500, DataL = -1500 };
            Assert.Equal(2000,  YaesuIfOutOffset.LoSlideHz("FT-991A", "DATA-U", 2400, 500, 700, offsets: o));
            Assert.Equal(-2000, YaesuIfOutOffset.LoSlideHz("FT-991A", "DATA-L", 2400, 500, 700, offsets: o));
        }

        // The DATA default follows menu 064 OTHER DISP when menu 062 is OTHERS (the page
        // passes 0 in PSK): + in DATA-U, - in DATA-L, IF SHIFT on top; a Settings value
        // still wins, and no other mode looks at it.
        [Theory]
        [InlineData("DATA-U",  1500,    0,  1500)]
        [InlineData("DATA-L",  1500,    0, -1500)]
        [InlineData("DATA-U", -3000,    0, -3000)]
        [InlineData("DATA-L", -3000,    0,  3000)]
        [InlineData("DATA-U",  1500,  500,  2000)]
        [InlineData("DATA-L",  1500,  500, -2000)]
        [InlineData("DATA-U",     0,    0,     0)]
        [InlineData("USB",     1500,    0,  1500)]   // SSB keeps its 1500
        [InlineData("CW-U",    1500,    0,     0)]
        [InlineData("DATA-FM", 1500,    0,     0)]
        public void The_991A_DATA_default_follows_menu_064(string mode, int dataOffsetHz, int shift, int expected)
        {
            Assert.Equal(expected, YaesuIfOutOffset.LoSlideHz("FT-991A", mode, 2400, shift, 700, dataOffsetHz: dataOffsetHz));
            Assert.Equal(69_450_000 + expected, YaesuIfOutOffset.DialIfHz("FT-991A", "A", mode, "0", shift, 40, dataOffsetHz: dataOffsetHz));
            Assert.Equal(69_450_000 + expected, YaesuIfOutOffset.ViewIfHz("FT-991A", "A", mode, "0", shift, 40, dataOffsetHz: dataOffsetHz));
        }

        [Fact]
        public void A_Settings_DATA_value_beats_menu_064()
        {
            var o = new Yaesu_Web_Control.Models.IfModeOffsets { DataU = 300, DataL = -300 };
            Assert.Equal(300,  YaesuIfOutOffset.LoSlideHz("FT-991A", "DATA-U", 2400, 0, 700, offsets: o, dataOffsetHz: 1500));
            Assert.Equal(-300, YaesuIfOutOffset.LoSlideHz("FT-991A", "DATA-L", 2400, 0, 700, offsets: o, dataOffsetHz: 1500));
        }

        // The RTTY filter sits -(shift / 2) from IF OUT, so the default follows the
        // radio's RTTY SHIFT FREQ (170 / 200 / 425 / 850 Hz); an unknown or zero shift
        // falls back to the radio's default 170 Hz.
        [Theory]
        [InlineData(170,  -85)]
        [InlineData(200, -100)]
        [InlineData(425, -212)]
        [InlineData(850, -425)]
        [InlineData(0,    -85)]
        public void The_991A_RTTY_default_follows_the_radios_shift(int shiftHz, int expected)
        {
            foreach (var mode in new[] { "RTTY-L", "RTTY-U" })
            {
                Assert.Equal(expected, YaesuIfOutOffset.LoSlideHz("FT-991A", mode, 2400, 0, 700, rttyShiftHz: shiftHz));
                Assert.Equal(69_450_000 + expected, YaesuIfOutOffset.DialIfHz("FT-991A", "A", mode, "0", 0, 40, rttyShiftHz: shiftHz));
                Assert.Equal(69_450_000 + expected, YaesuIfOutOffset.ViewIfHz("FT-991A", "A", mode, "0", 0, 40, rttyShiftHz: shiftHz));
            }
            // Only RTTY follows it; a Settings value still wins.
            Assert.Equal(1500, YaesuIfOutOffset.LoSlideHz("FT-991A", "USB", 2400, 0, 700, rttyShiftHz: shiftHz));
            var o = new Yaesu_Web_Control.Models.IfModeOffsets { RttyL = -90 };
            Assert.Equal(-90, YaesuIfOutOffset.LoSlideHz("FT-991A", "RTTY-L", 2400, 0, 700, offsets: o, rttyShiftHz: shiftHz));
        }

        [Fact]
        public void The_991A_settings_override_only_the_modes_they_name()
        {
            var o = new Yaesu_Web_Control.Models.IfModeOffsets { Usb = -1400, DataU = 0, CwU = -650 };
            Assert.Equal(-1400, YaesuIfOutOffset.LoSlideHz("FT-991A", "USB", 2400, 0, 700, offsets: o));
            Assert.Equal(0,     YaesuIfOutOffset.LoSlideHz("FT-991A", "DATA-U", 2400, 0, 700, offsets: o));
            Assert.Equal(-650,  YaesuIfOutOffset.LoSlideHz("FT-991A", "CW-U", 2400, 0, 700, offsets: o));
            Assert.Equal(-1500, YaesuIfOutOffset.LoSlideHz("FT-991A", "LSB", 2400, 0, 700, offsets: o));   // untouched
            Assert.Equal(69_450_000 - 1400, YaesuIfOutOffset.DialIfHz("FT-991A", "A", "USB", "0", 0, 40, offsets: o));
            // The overrides belong to the 991A; another model ignores them.
            Assert.Equal(1500, YaesuIfOutOffset.LoSlideHz("FTdx101MP", "USB", 2400, 0, 700, offsets: o));
        }

        [Fact]
        public void The_991A_views_the_dial_in_DATA_modes_not_a_held_filter_centre()
        {
            var o = new Yaesu_Web_Control.Models.IfModeOffsets { DataU = -1000, DataL = 1000 };
            Assert.Equal(69_450_000 - 1000, YaesuIfOutOffset.ViewIfHz("FT-991A", "A", "DATA-U", "0", 0, 40, offsets: o));
            Assert.Equal(69_450_000 + 1000, YaesuIfOutOffset.ViewIfHz("FT-991A", "A", "DATA-L", "0", 0, 40, offsets: o));
            Assert.Equal(69_450_000, YaesuIfOutOffset.ViewIfHz("FT-991A", "A", "DATA-U", "0", 0, 40));
        }

        [Theory]
        [InlineData("FT-991A",   69_445_000, true)]    // the default centre, on the tap
        [InlineData("FT-991A",   69_950_000, true)]    // within 1 MHz
        [InlineData("FT-991A",    9_000_000, false)]   // the old default: no tap, keep the set centre
        [InlineData("FT-991A",   14_074_000, false)]   // an RF-fed SDR
        [InlineData("FTdx101MP",  9_000_000, true)]    // other models are unchanged
        public void Only_a_991A_SDR_near_69_450_MHz_uses_the_tap(string model, long centre, bool expected)
            => Assert.Equal(expected, YaesuIfOutOffset.IfOutTapInUse(model, "A", centre));

        // ---- reading the JavaScript ----------------------------------------

        private static int ParseConstant(string text, string name)
        {
            var m = Regex.Match(text, @"const\s+" + name + @"\s*=\s*(-?\d+)\s*;");
            Assert.True(m.Success, $"{name} not found in if-out-offset.js");
            return int.Parse(m.Groups[1].Value);
        }

        private static string LocateJavaScript()
        {
            const string relative = "wwwroot/js/sdr/if-out-offset.js";
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null)
            {
                string candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            throw new FileNotFoundException(
                $"Could not find {relative} above {AppContext.BaseDirectory}. This test " +
                "compares the C# LO-slide constants against the browser's copy and needs both.");
        }
    }
}
