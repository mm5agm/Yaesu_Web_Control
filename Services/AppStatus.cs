namespace Yaesu_Web_Control.Services
{
    public static class AppStatus
    {
        public static string InitializationStatus { get; set; } = "initializing";

        /// <summary>A plain sentence for the pages while the radio isn't connected
        /// (port busy, port missing, radio not answering); null otherwise (#460).</summary>
        public static string? InitializationMessage { get; set; }
    }
}
