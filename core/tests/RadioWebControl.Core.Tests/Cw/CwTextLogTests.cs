using RadioWebControl.Core.Services.Cw;

namespace RadioWebControl.Core.Tests.Cw
{
    public class CwTextLogTests
    {
        private DateTime _now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        private CwTextLog Log(int max = 100) => new(max, () => _now);

        [Fact]
        public void A_cursor_gets_only_what_is_new()
        {
            var log = Log();
            log.Append("CQ ");
            long cursor = log.Total;
            log.Append("DE");
            Assert.Equal("DE", log.Read(cursor, out bool truncated));
            Assert.False(truncated);
            Assert.Equal("", log.Read(log.Total, out _));
            Assert.Equal("", log.Read(long.MaxValue, out _));
        }

        [Fact]
        public void Text_lost_off_the_front_is_reported()
        {
            var log = Log(4);
            log.Append("ABC");
            log.Append("DEF");
            Assert.Equal("CDEF", log.Read(0, out bool truncated));
            Assert.True(truncated);
            Assert.Equal("CDEF", log.ReadRecent(30));
        }

        [Fact]
        public void Recent_is_what_came_in_that_time()
        {
            var log = Log();
            log.Append("OLD ");
            _now = _now.AddSeconds(40);
            log.Append("NEW");
            _now = _now.AddSeconds(20);
            Assert.Equal("NEW", log.ReadRecent(30));
            Assert.Equal("", log.ReadRecent(10));
            Assert.Equal("OLD NEW", log.ReadRecent(100));
        }

        [Fact]
        public void Clearing_does_not_rewind_the_cursor()
        {
            var log = Log();
            log.Append("CQ");
            log.Clear();
            Assert.Equal(2, log.Total);
            Assert.Equal("", log.ReadRecent(30));
            log.Append("DE");
            Assert.Equal("DE", log.Read(2, out bool truncated));
            Assert.False(truncated);
        }
    }
}
