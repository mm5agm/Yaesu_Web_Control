namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>
    /// Keeps the newest few milliseconds of queued microphone audio when a
    /// Voice Setup try starts. The try starts a moment after the beep, so a
    /// word begun straight away lost its first sound: "thirty metres" without
    /// its soft "th" was heard as "forty metres" (Colin, 2026-12-02).
    /// </summary>
    public static class AudioTail
    {
        /// <summary>Bytes in <paramref name="ms"/> of 48 kHz, 16-bit, mono audio, rounded to whole samples.</summary>
        public static long BytesFor(int ms, int sampleRate = 48_000, int bytesPerSample = 2) =>
            Math.Max(0, (long)sampleRate * ms / 1000) * bytesPerSample;

        /// <summary>
        /// Drops the oldest chunks so at most <paramref name="keepBytes"/> stay.
        /// A chunk cut part-way comes back as the partial chunk and the offset
        /// to start reading it from; the rest stay queued. Returns the bytes left.
        /// </summary>
        public static long KeepLast(Queue<byte[]> chunks, long keepBytes, out byte[]? partial, out int partialPos)
        {
            partial = null;
            partialPos = 0;
            long queued = chunks.Sum(c => (long)c.Length);
            while (chunks.Count > 0 && queued - chunks.Peek().Length >= keepBytes)
                queued -= chunks.Dequeue().Length;
            if (chunks.Count > 0 && queued > keepBytes)
            {
                partial = chunks.Dequeue();
                partialPos = (int)(queued - keepBytes);
                queued = keepBytes;
            }
            return queued;
        }
    }
}
