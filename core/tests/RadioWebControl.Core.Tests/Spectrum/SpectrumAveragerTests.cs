using RadioWebControl.Core.Services.Spectrum;

namespace RadioWebControl.Core.Tests.Spectrum
{
    public class SpectrumAveragerTests
    {
        [Fact]
        public void The_average_is_the_plain_mean_while_it_is_young()
        {
            var a = new SpectrumAverager(10);
            a.Add(new[] { 2f }, 0.001);
            a.Add(new[] { 4f }, 0.001);
            a.Add(new[] { 6f }, 0.001);
            Assert.Equal(4f, a.Average![0], 3);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(1000)]
        public void The_smoothing_depends_on_time_not_on_the_number_of_frames(int frames)
        {
            // One time constant must give 1 - e^-1 regardless of the frame count.
            var a = new SpectrumAverager(0.1);
            for (int i = 0; i < 2000; i++) a.Add(new[] { 0f }, 0.01);
            for (int i = 0; i < frames; i++) a.Add(new[] { 1f }, 0.1 / frames);
            Assert.Equal(1 - Math.Exp(-1), a.Average![0], 3);
        }

        [Fact]
        public void A_zero_time_constant_keeps_only_the_latest_frame()
        {
            var a = new SpectrumAverager(0);
            a.Add(new[] { 1f, 1f }, 0.01);
            a.Add(new[] { 3f, 5f }, 0.01);
            Assert.Equal(new[] { 3f, 5f }, a.Average);
        }

        [Fact]
        public void Reset_and_a_length_change_start_the_average_again()
        {
            var a = new SpectrumAverager(1);
            a.Add(new[] { 10f }, 0.01);
            a.Reset();
            a.Add(new[] { 2f }, 0.01);
            Assert.Equal(2f, a.Average![0]);
            a.Add(new[] { 7f, 7f }, 0.01);
            Assert.Equal(new[] { 7f, 7f }, a.Average);
        }
    }
}
