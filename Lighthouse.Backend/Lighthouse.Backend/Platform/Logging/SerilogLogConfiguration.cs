using Lighthouse.Backend.Services.Interfaces;
using Serilog.Core;
using Serilog.Events;
using System.Diagnostics.CodeAnalysis;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Platform.Logging
{
    public class SerilogLogConfiguration : ILogConfiguration
    {
        private const string LogsNotFoundMessage = "Logs not Found";

        private readonly IConfiguration configuration;
        private readonly IFileSystemService fileSystem;
        private readonly string logFolderPath;

        public SerilogLogConfiguration(IConfiguration configuration, IFileSystemService fileSystem)
        {
            this.configuration = configuration;
            this.fileSystem = fileSystem;

            SupportedLogLevels = Enum.GetNames<LogEventLevel>();

            // The saved level applies only after the start-up banner: the desktop shell reads the address from it,
            // and it is an Information entry.
            LoggingLevelSwitch = new LoggingLevelSwitch
            {
                MinimumLevel = LogEventLevel.Information
            };

            logFolderPath = GetLogsFolderPath();
        }

        public LoggingLevelSwitch LoggingLevelSwitch { get; }

        public string CurrentLogLevel => LoggingLevelSwitch.MinimumLevel.ToString();

        public string[] SupportedLogLevels { get; }

        public string? LogPath => string.IsNullOrEmpty(logFolderPath) ? null : logFolderPath;

        public string GetLogs(int? tailBytes = null)
        {
            if (string.IsNullOrEmpty(logFolderPath))
            {
                return LogsNotFoundMessage;
            }

            try
            {
                var logFiles = fileSystem.GetFiles(logFolderPath, "*.txt");

                if (logFiles.Length == 0)
                {
                    return LogsNotFoundMessage;
                }

                var newestFile = logFiles
                    .Select(file => new FileInfo(file))
                    .OrderByDescending(fi => fi.LastWriteTime)
                    .First();

                using var stream = fileSystem.OpenFile(newestFile.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

                if (tailBytes is null || stream.Length <= tailBytes.Value)
                {
                    using var whole = new StreamReader(stream);
                    return whole.ReadToEnd();
                }

                // Reading the byte before the tail is what tells a tail that already begins on a line
                // of its own from one that begins half-way through a line. Without it, a tail that
                // happened to land exactly on a line start would have that whole line trimmed off it.
                var startOfTail = stream.Length - tailBytes.Value;
                stream.Seek(startOfTail - 1, SeekOrigin.Begin);
                var landedOnALineBoundary = stream.ReadByte() == '\n';

                using var reader = new StreamReader(stream);
                var tail = reader.ReadToEnd();

                return landedOnALineBoundary ? tail : FromTheFirstWholeLineIn(tail);
            }
            catch (Exception)
            {
                return LogsNotFoundMessage;
            }
        }

        /// <summary>
        /// A byte offset from the end of the file lands wherever it lands: part-way through a line, and
        /// possibly part-way through a multi-byte character. Everything before the first newline is that
        /// fragment, so dropping it cures both at once. A tail holding no newline at all is one enormous
        /// line, and half of it is still better than none.
        /// </summary>
        private static string FromTheFirstWholeLineIn(string tail)
        {
            var firstLineBreak = tail.IndexOf('\n');

            return firstLineBreak < 0 ? tail : tail[(firstLineBreak + 1)..];
        }

        public bool Supports([NotNullWhen(true)] string? level)
            => level is not null && SupportedLogLevels.Contains(level);

        public void SetLogLevel(string level)
        {
            LoggingLevelSwitch.MinimumLevel = ParseLogLevelFromString(level);
        }

        private LogEventLevel ParseLogLevelFromString(string logLevel)
        {
            if (!Supports(logLevel))
            {
                return LogEventLevel.Information;
            }

            return Enum.Parse<LogEventLevel>(logLevel);
        }

        private string GetLogsFolderPath()
        {
            var writeToSection = configuration.GetSection("Serilog:WriteTo").GetChildren();
            var fileSink = writeToSection
                .FirstOrDefault(sink => sink["Name"] == "File");

            if (fileSink == null)
            {
                return string.Empty;
            }

            var logFilePathPattern = fileSink["Args:path"];
            if (logFilePathPattern == null)
            {
                return string.Empty;
            }

            var path = Path.GetDirectoryName(Path.GetFullPath(logFilePathPattern));
            return path ?? string.Empty;
        }
    }
}