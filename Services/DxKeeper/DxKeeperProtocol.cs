namespace Yaesu_Web_Control.Services.DxKeeper
{
    /// <summary>
    /// Messages for DXLab DXKeeper's TCP port (DXKeeper TCP/IP Directives,
    /// dxlabsuite.com). Each message is two ADIF-style fields,
    /// &lt;command:N&gt;name&lt;parameters:N&gt;fields, where N is the length of
    /// what follows the tag. DXKeeper listens on its base port + 1 (52001
    /// by default) and closes the connection after each directive.
    /// </summary>
    public static class DxKeeperProtocol
    {
        /// <summary>
        /// An "externallog" directive that logs the QSO in a WSJT-X ADIF
        /// record, or null if there's no record in it. DeduceMissing and
        /// QueryCallbook fill in what WSJT-X doesn't send (country, zones,
        /// name), as DXKeeper does for a QSO typed in its Capture window.
        /// Uploads (LoTW, eQSL, Club Log, QRZ) are left to DXKeeper's own
        /// settings.
        /// </summary>
        public static string? ExternalLog(string adif)
        {
            var record = Record(adif);
            if (record is null) return null;
            var parameters = Field("ExternalLogADIF", record + "<EOR>")
                + Field("DeduceMissing", "Y")
                + Field("QueryCallbook", "Y");
            return Field("command", "externallog") + Field("parameters", parameters);
        }

        /// <summary>&lt;name:length&gt;value, the ADIF field syntax DXKeeper reads.</summary>
        public static string Field(string name, string value) => "<" + name + ":" + value.Length + ">" + value;

        /// <summary>
        /// The one QSO in WSJT-X's ADIF text, without its header and &lt;EOR&gt;,
        /// on one line; or null if there isn't one.
        /// </summary>
        public static string? Record(string adif)
        {
            var text = adif ?? "";
            int eoh = text.IndexOf("<EOH>", StringComparison.OrdinalIgnoreCase);
            if (eoh >= 0) text = text[(eoh + 5)..];
            int eor = text.IndexOf("<EOR>", StringComparison.OrdinalIgnoreCase);
            if (eor < 0) return null;
            var record = text[..eor].Replace("\r", " ").Replace("\n", " ").Trim();
            return record.Length == 0 ? null : record;
        }
    }
}
