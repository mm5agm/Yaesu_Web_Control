using System.Globalization;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Polls mode-dependent CAT menu items that affect IF OUT offset and spur
    /// suppression (FT-991A menu 062/064 DATA offset, FTdx101 menu 010405 DATA
    /// SHIFT, and RTTY SHIFT FREQ) directly from the backend polling loop so
    /// server state does not depend on any browser page calling CatController.
    /// </summary>
    public static class IfMenuStatePoller
    {
        public static bool IsDataMode(string? mode) =>
            string.Equals(mode, "DATA-U", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(mode, "DATA-L", StringComparison.OrdinalIgnoreCase);

        public static bool IsRttyMode(string? mode) =>
            string.Equals(mode, "RTTY-L", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(mode, "RTTY-U", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// True when either VFO is in a mode whose required menu value has not
        /// yet been read from the radio since the current CAT connection started.
        /// </summary>
        public static bool NeedsInitialPoll(string? radioModel, RadioStateService state)
        {
            bool inData = IsDataMode(state.ModeA) || IsDataMode(state.ModeB);
            if (inData)
            {
                if (radioModel == "FT-991A" && !state.DataOffsetKnown) return true;
                if (radioModel is "FTdx101MP" or "FTdx101D" && !state.DataShiftKnown) return true;
            }

            bool inRtty = IsRttyMode(state.ModeA) || IsRttyMode(state.ModeB);
            if (inRtty && !state.RttyShiftKnown && RttyToneMap.For(radioModel)?.ShiftFreq != null)
                return true;

            return false;
        }

        /// <summary>
        /// Parses the value portion of a Yaesu <c>EX{address}{value};</c> reply.
        /// Returns null when the response is empty or does not match the address.
        /// </summary>
        public static string? ParseExValue(string? response, string? address)
        {
            if (string.IsNullOrWhiteSpace(response) || string.IsNullOrEmpty(address))
                return null;

            var body = response.Trim().TrimEnd(';');
            if (!body.StartsWith("EX", StringComparison.OrdinalIgnoreCase))
                return null;
            body = body.Substring(2);
            if (!body.StartsWith(address, StringComparison.OrdinalIgnoreCase))
                return null;
            var code = body.Substring(address.Length);
            return code.Length == 0 ? null : code;
        }

        /// <summary>
        /// Queries only the menu items relevant to the currently active VFO
        /// mode(s) and radio model. Issues zero CAT commands when neither VFO
        /// is in DATA or RTTY mode.
        /// </summary>
        public static async Task PollAsync(
            string? radioModel,
            RadioStateService state,
            Func<string, CancellationToken, Task<string?>> sendCommandAsync,
            CancellationToken ct)
        {
            bool inData = IsDataMode(state.ModeA) || IsDataMode(state.ModeB);
            if (inData)
            {
                if (radioModel == "FT-991A")
                {
                    var modeReply = await sendCommandAsync("EX062;", ct);
                    var mode = ParseExValue(modeReply, "062");
                    if (mode == "0")
                    {
                        state.DataOffsetHz = 0;
                        state.DataOffsetKnown = true;
                    }
                    else if (mode == "1")
                    {
                        var dispReply = await sendCommandAsync("EX064;", ct);
                        var disp = ParseExValue(dispReply, "064");
                        if (int.TryParse(disp, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int hz)
                            && hz >= -3000 && hz <= 3000)
                        {
                            state.DataOffsetHz = hz;
                            state.DataOffsetKnown = true;
                        }
                    }
                }
                else if (radioModel is "FTdx101MP" or "FTdx101D")
                {
                    var reply = await sendCommandAsync("EX010405;", ct);
                    var code = ParseExValue(reply, "010405");
                    if (int.TryParse(code, NumberStyles.Integer, CultureInfo.InvariantCulture, out int hz)
                        && hz >= 0 && hz <= 3000)
                    {
                        state.DataShiftHz = hz;
                        state.DataShiftKnown = true;
                    }
                }
            }

            bool inRtty = IsRttyMode(state.ModeA) || IsRttyMode(state.ModeB);
            if (inRtty)
            {
                var addr = RttyToneMap.For(radioModel);
                if (!string.IsNullOrEmpty(addr?.ShiftFreq))
                {
                    var reply = await sendCommandAsync($"EX{addr.ShiftFreq};", ct);
                    var code = ParseExValue(reply, addr.ShiftFreq);
                    var shiftHz = RttyToneMap.ShiftHzFromCode(code);
                    if (shiftHz.HasValue)
                    {
                        state.RttyShiftHz = shiftHz.Value;
                        state.RttyShiftKnown = true;
                    }
                }
            }
        }
    }
}
