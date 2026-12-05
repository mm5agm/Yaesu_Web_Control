using System.IO.Ports;
using System.Text;
using RadioWebControl.Core.Services.Rotator;

namespace Yaesu_Web_Control.Services.Rotator
{
    /// <summary>
    /// The rotator controller's COM port for core <see cref="RotatorService"/>:
    /// 8 data bits, no parity, 1 stop bit, no handshake, DTR and RTS left low.
    /// </summary>
    public sealed class SerialRotatorPort : IRotatorPort
    {
        private readonly SerialPort _port;
        private readonly StringBuilder _line = new();

        public SerialRotatorPort(string portName, int baud)
        {
            _port = new SerialPort(portName, baud, Parity.None, 8, StopBits.One)
            {
                Handshake = Handshake.None,
                DtrEnable = false,
                RtsEnable = false,
                Encoding = Encoding.ASCII,
                WriteTimeout = 1000,
            };
            _port.Open();
            _port.DiscardInBuffer();
        }

        public static IRotatorPort Open(string portName, int baud) => new SerialRotatorPort(portName, baud);

        public void Write(string text) => _port.Write(text);

        public string? ReadLine(int timeoutMs)
        {
            var until = Environment.TickCount64 + timeoutMs;
            while (true)
            {
                var left = until - Environment.TickCount64;
                if (left <= 0) return null;
                _port.ReadTimeout = (int)left;
                int c;
                try { c = _port.ReadChar(); }
                catch (TimeoutException) { return null; }
                if (c is '\r' or '\n')
                {
                    if (_line.Length == 0) continue;
                    var s = _line.ToString();
                    _line.Clear();
                    return s;
                }
                if (_line.Length < 200) _line.Append((char)c);
            }
        }

        public void Dispose() => _port.Dispose();
    }
}
