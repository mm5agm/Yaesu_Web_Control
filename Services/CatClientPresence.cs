namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Programs connected to YWC's CAT ports: WSJT-X and other Hamlib
    /// programs on the rigctld port, N1MM and HRD Logbook on their own ports, and N3FJP's ACL, which YWC connects to. While any is
    /// connected, closing the last browser tab doesn't close YWC, because
    /// those programs would lose the radio (W2JAZ, 2026-11-27).
    /// </summary>
    public sealed class CatClientPresence
    {
        private int _rigctld;
        private int _n1mm;
        private int _hrd;
        private int _acLog;

        public void RigctldConnected() => Interlocked.Increment(ref _rigctld);
        public void RigctldDisconnected() => DecrementToZero(ref _rigctld);
        public void N1mmConnected() => Interlocked.Increment(ref _n1mm);
        public void N1mmDisconnected() => DecrementToZero(ref _n1mm);

        public void HrdConnected() => Interlocked.Increment(ref _hrd);
        public void HrdDisconnected() => DecrementToZero(ref _hrd);
        public void AcLogConnected() => Interlocked.Increment(ref _acLog);
        public void AcLogDisconnected() => DecrementToZero(ref _acLog);

        public int Rigctld => Volatile.Read(ref _rigctld);
        public int N1mm => Volatile.Read(ref _n1mm);
        public int Hrd => Volatile.Read(ref _hrd);
        public int AcLog => Volatile.Read(ref _acLog);
        public bool Any => Rigctld > 0 || N1mm > 0 || Hrd > 0 || AcLog > 0;

        /// <summary>For the log: "1 rigctld program (WSJT-X or a logger), 1 N1MM connection".</summary>
        public string Describe()
        {
            var parts = new List<string>();
            int r = Rigctld, n = N1mm, h = Hrd, a = AcLog;
            if (r > 0) parts.Add(r == 1 ? "1 rigctld program (WSJT-X or a logger)" : $"{r} rigctld programs (WSJT-X or loggers)");
            if (n > 0) parts.Add(n == 1 ? "1 N1MM connection" : $"{n} N1MM connections");
            if (h > 0) parts.Add(h == 1 ? "1 HRD Logbook connection" : $"{h} HRD Logbook connections");
            if (a > 0) parts.Add("N3FJP's Amateur Contact Log");
            return parts.Count == 0 ? "none" : string.Join(", ", parts);
        }

        private static void DecrementToZero(ref int count)
        {
            while (true)
            {
                int now = Volatile.Read(ref count);
                if (now <= 0) return;
                if (Interlocked.CompareExchange(ref count, now - 1, now) == now) return;
            }
        }
    }
}
