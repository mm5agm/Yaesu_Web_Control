using System;
using System.Collections.Generic;
using System.Text;

namespace RadioWebControl.Core.Services.Cw
{
    /// <summary>
    /// The decoded text one decoder has produced, and a cursor into it, so a
    /// page can ask for what is new, or for the last half minute when the
    /// operator changes which decoder they are reading.
    ///
    /// The cursor counts every character ever added. Clearing does not rewind
    /// it: an old cursor would then look current.
    ///
    /// Not thread-safe: the apps' reader services hold their own lock.
    /// </summary>
    public sealed class CwTextLog
    {
        private readonly int _maxLength;
        private readonly Func<DateTime> _clock;
        private readonly StringBuilder _text = new();
        private readonly Queue<(long End, DateTime At)> _added = new();

        /// <param name="maxLength">Characters kept; the oldest go first.</param>
        public CwTextLog(int maxLength, Func<DateTime>? clock = null)
        {
            _maxLength = maxLength;
            _clock = clock ?? (() => DateTime.UtcNow);
        }

        /// <summary>The cursor: characters added since the start.</summary>
        public long Total { get; private set; }

        private long Oldest => Total - _text.Length;

        public void Append(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _text.Append(text);
            Total += text.Length;
            _added.Enqueue((Total, _clock()));
            if (_text.Length > _maxLength) _text.Remove(0, _text.Length - _maxLength);
            while (_added.Count > 0 && _added.Peek().End <= Oldest) _added.Dequeue();
        }

        public void Clear()
        {
            _text.Clear();
            _added.Clear();
        }

        /// <summary>Everything added since the cursor, or what is left of it.</summary>
        public string Read(long since, out bool truncated)
        {
            long oldest = Oldest;
            truncated = since < oldest;
            long from = Math.Max(since, oldest);
            return from >= Total ? "" : _text.ToString((int)(from - oldest), (int)(Total - from));
        }

        /// <summary>What was added in the last so many seconds.</summary>
        public string ReadRecent(double seconds)
        {
            DateTime after = _clock() - TimeSpan.FromSeconds(seconds);
            long from = Oldest;
            foreach (var (end, at) in _added)
            {
                if (at >= after) break;
                from = end;
            }
            return Read(from, out _);
        }
    }
}
