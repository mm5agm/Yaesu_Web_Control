namespace Yaesu_Web_Control.Services
{
    /// <summary>The radio answered a set command with "?;" (refused it).</summary>
    public sealed class CatRejectedException : Exception
    {
        public string Command { get; }

        public CatRejectedException(string command)
            : base($"The radio refused the command {command}")
        {
            Command = command;
        }
    }
}
