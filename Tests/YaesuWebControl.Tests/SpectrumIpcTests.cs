using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Xunit;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

public class SpectrumIpcTests
{
    [Fact]
    public async Task WriteSpectrum16Async_RoundTripsExactHeaderAndBins()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var client = new TcpClient();
            var acceptTask = listener.AcceptTcpClientAsync();
            await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
            using var server = await acceptTask;

            var writer = new FrameWriter(server.GetStream());
            var reader = new FrameReader(client.GetStream());

            short[] expected = { -1600, -1234, -855, -1, 0, -420 };
            await writer.WriteSpectrum16Async(42UL, 69_450_000L, 8_000_000L, expected, CancellationToken.None);

            var msg = await reader.ReadAsync(CancellationToken.None);
            var sf = Assert.IsType<SpectrumFrame16Msg>(msg);
            try
            {
                Assert.Equal(42UL, sf.Sequence);
                Assert.Equal(69_450_000L, sf.CentreHz);
                Assert.Equal(8_000_000L, sf.SpanHz);
                Assert.Equal(expected.Length, sf.BinCount);
                Assert.Equal(expected.Length * 2, sf.ByteLength);
                for (int i = 0; i < expected.Length; i++)
                {
                    short actual = BinaryPrimitives.ReadInt16LittleEndian(sf.PackedBins.AsSpan(i * 2, 2));
                    Assert.Equal(expected[i], actual);
                }
            }
            finally
            {
                sf.ReturnToPool();
            }
        }
        finally
        {
            listener.Stop();
        }
    }

    [Theory]
    [InlineData(-160.0f, -1600)]
    [InlineData(-85.44f, -854)]
    [InlineData(-85.46f, -855)]
    [InlineData(0.0f, 0)]
    [InlineData(-5000.0f, short.MinValue)]
    [InlineData(5000.0f, short.MaxValue)]
    [InlineData(float.NaN, short.MinValue)]
    [InlineData(float.NegativeInfinity, short.MinValue)]
    [InlineData(float.PositiveInfinity, short.MaxValue)]
    public void QuantizeDbToTenths_HandlesRoundingSaturationAndNonFinite(float db, short expected)
    {
        Assert.Equal(expected, FrameWriter.QuantizeDbToTenths(db));
    }
}
