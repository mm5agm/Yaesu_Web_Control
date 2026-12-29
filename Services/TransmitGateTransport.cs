using System.Text;
using Yaesu_Web_Control.Services.Voice;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// The last thing every CAT command passes on its way to the radio, whoever
    /// sent it: a page, WSJT-X, a logger or a macro. While transmitting isn't
    /// allowed (another radio is connected, see ConnectedRadios) it drops the
    /// commands that would key the radio and lets the rest through. Commands that
    /// stop transmitting always go. <c>keying</c> is called before one that keys goes out.
    /// </summary>
    internal sealed class TransmitGateTransport(ICatTransport inner, Func<string?> refusal, ILogger logger, Action? keying = null) : ICatTransport
    {
        public string PortName => inner.PortName;
        public int BaudRate => inner.BaudRate;
        public bool IsOpen => inner.IsOpen;
        public int BytesToRead => inner.BytesToRead;

        public event Action<string>? DataReceived
        {
            add => inner.DataReceived += value;
            remove => inner.DataReceived -= value;
        }

        public void Open() => inner.Open();
        public string ReadExisting() => inner.ReadExisting();
        public void Close() => inner.Close();
        public bool RaiseRts() => inner.RaiseRts();
        public void LowerRts() => inner.LowerRts();
        public void Dispose() => inner.Dispose();

        public void Write(byte[] buffer, int offset, int count)
        {
            var text = Encoding.ASCII.GetString(buffer, offset, count);
            bool keys = Keys(text);
            if (!keys || refusal() is not { } why)
            {
                if (keys) keying?.Invoke();
                inner.Write(buffer, offset, count);
                return;
            }
            var parts = text.Split(';');
            var kept = string.Join(';', parts.Where(p => !Keys(p)));
            logger.LogWarning("CAT: {Command} not sent. {Why}", string.Join(' ', parts.Where(Keys).Select(p => p.Trim() + ";")), why);
            if (kept.Length == 0) return;
            var bytes = Encoding.ASCII.GetBytes(kept);
            inner.Write(bytes, 0, bytes.Length);
        }

        /// <summary>True if any command in the text could start a transmission.</summary>
        internal static bool Keys(string text) =>
            text.Split(';').Any(c => VoiceTransmitGate.CommandStartsTransmit(
                new string(c.Where(ch => ch > ' ' && ch < 127).ToArray()).ToUpperInvariant()));
    }
}
