using System;
using System.IO;
using RadioWebControl.Core.Services;

namespace RadioWebControl.Core.Tests
{
    /// <summary>These are where users' files already are, so they must never change.</summary>
    public class DataFoldersTests
    {
        [Theory]
        [InlineData("Yaesu Web Control")]
        [InlineData("Icom Web Control")]
        public void AnAppsFolderIsWhereItHasAlwaysBeen(string app)
            => Assert.Equal(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MM5AGM", app),
                DataFolders.ForApp(app));

        [Fact]
        public void RecordingsStayInTheMusicFolder()
            => Assert.Equal(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "Icom Web Control Recordings"),
                DataFolders.RecordingsFor("Icom Web Control"));
    }
}
