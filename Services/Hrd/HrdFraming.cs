using System.Buffers.Binary;
using System.Text;

namespace Yaesu_Web_Control.Services.Hrd
{
    /// <summary>
    /// The two message formats of Ham Radio Deluxe's Rig Control IP server
    /// (port 7809), which HRD Logbook and other programs connect to.
    ///
    /// HRD v5 and later: a 16-byte header then the command as UTF-16LE text
    /// with a NUL at the end. The header is four little-endian 32-bit words:
    /// the total size in bytes (header included), 0x1234ABCD, 0xABCD1234,
    /// and a checksum that is always 0. Replies use the same format.
    ///
    /// HRD v4: the command as plain ASCII ending in a carriage return; the
    /// reply is plain text.
    ///
    /// A program picks one format when it connects, so the reader works out
    /// which one each message uses and the reply goes back the same way.
    /// </summary>
    public static class HrdFraming
    {
        public const int HeaderSize = 16;
        public const uint Magic1 = 0x1234ABCD;
        public const uint Magic2 = 0xABCD1234;

        /// <summary>No real command is anywhere near this long.</summary>
        public const int MaxMessageBytes = 64 * 1024;

        /// <summary>A v5 message: header, UTF-16LE text, NUL.</summary>
        public static byte[] EncodeBinary(string text)
        {
            int textBytes = Encoding.Unicode.GetByteCount(text);
            int size = HeaderSize + textBytes + 2;
            var bytes = new byte[size];
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0), (uint)size);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), Magic1);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(8), Magic2);
            // bytes 12-15: checksum, always 0. The two NUL bytes at the end are already 0.
            Encoding.Unicode.GetBytes(text, 0, text.Length, bytes, HeaderSize);
            return bytes;
        }

        /// <summary>A v4 reply: plain text, as HRD v4 sends it.</summary>
        public static byte[] EncodeText(string text) => Encoding.ASCII.GetBytes(text);

        /// <summary>True when the bytes start like a v5 message (both magic words at 4-11).</summary>
        public static bool LooksBinary(ReadOnlySpan<byte> data) =>
            data.Length >= 12
            && BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4)) == Magic1
            && BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(8)) == Magic2;
    }

    /// <summary>
    /// Collects bytes from one connection and hands out whole commands.
    /// </summary>
    public sealed class HrdFrameReader
    {
        private readonly List<byte> _buffer = new();

        /// <summary>Set when the bytes made no sense and were thrown away.</summary>
        public bool Discarded { get; private set; }

        public void Append(ReadOnlySpan<byte> data)
        {
            foreach (var b in data) _buffer.Add(b);
            if (_buffer.Count > HrdFraming.MaxMessageBytes)
            {
                _buffer.Clear();
                Discarded = true;
            }
        }

        /// <summary>
        /// The next whole command, if one has arrived, and whether it came in
        /// the v5 binary format (so the reply goes back the same way).
        /// </summary>
        public bool TryTake(out string command, out bool binary)
        {
            command = "";
            binary = false;
            while (_buffer.Count > 0)
            {
                var span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_buffer);
                if (span.Length >= 12 && HrdFraming.LooksBinary(span))
                {
                    uint size = BinaryPrimitives.ReadUInt32LittleEndian(span);
                    if (size < HrdFraming.HeaderSize || size > HrdFraming.MaxMessageBytes)
                    {
                        // A size no real message has: drop it and carry on.
                        _buffer.Clear();
                        Discarded = true;
                        return false;
                    }
                    if (span.Length < size) return false;
                    var text = Encoding.Unicode.GetString(span.Slice(HrdFraming.HeaderSize, (int)size - HrdFraming.HeaderSize));
                    _buffer.RemoveRange(0, (int)size);
                    command = text.TrimEnd('\0').Trim();
                    binary = true;
                    return true;
                }

                if (span.Length < 12 && !span.Contains((byte)'\r') && !span.Contains((byte)'\n'))
                    return false; // could be the start of either format: wait

                int end = span.IndexOfAny((byte)'\r', (byte)'\n');
                if (end < 0) return false; // text with no end yet
                var line = Encoding.ASCII.GetString(span.Slice(0, end));
                _buffer.RemoveRange(0, end + 1);
                line = line.Trim('\0', ' ', '\t');
                if (line.Length == 0) continue; // the \n of a \r\n pair
                command = line;
                return true;
            }
            return false;
        }
    }
}
