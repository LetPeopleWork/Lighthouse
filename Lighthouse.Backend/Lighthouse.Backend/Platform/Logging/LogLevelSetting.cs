using System.Diagnostics.CodeAnalysis;

namespace Lighthouse.Backend.Platform.Logging
{
    public class LogLevelSetting(ILogConfiguration logConfiguration, ILogLevelStore store, IConfiguration configuration, ILogger<LogLevelSetting> logger) : ILogLevelSetting
    {
        private const string ConfiguredLevelKey = "Serilog:MinimumLevel:Default";

        private const string LevelWhenNoneIsGiven = "Warning";

        public void Change(string level)
        {
            logConfiguration.SetLogLevel(level);
            Keep(logConfiguration.CurrentLogLevel);
        }

        public void UseSavedLevel()
        {
            string? saved;
            try
            {
                saved = store.Read();
            }
            catch (Exception ex)
            {
                // Nothing is saved now: it could overwrite a level that was chosen and is only unreadable for the moment.
                logger.LogError(ex, "The saved log level could not be read from the database. The configured level, or else {Level}, applies until the next start. Make the database reachable again, then restart Lighthouse.", LevelWhenNoneIsGiven);
                logConfiguration.SetLogLevel(ConfiguredLevel() ?? LevelWhenNoneIsGiven);
                return;
            }

            if (IsALevel(saved))
            {
                logConfiguration.SetLogLevel(saved);
                return;
            }

            var configured = ConfiguredLevel();
            logConfiguration.SetLogLevel(configured ?? LevelWhenNoneIsGiven);
            if (configured is not null)
            {
                Keep(configured);
            }
        }

        private string? ConfiguredLevel()
        {
            var configured = configuration[ConfiguredLevelKey];

            return IsALevel(configured) ? configured : null;
        }

        private bool IsALevel([NotNullWhen(true)] string? level)
            => level is not null && logConfiguration.SupportedLogLevels.Contains(level);

        private void Keep(string level)
        {
            try
            {
                store.Save(level);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The log level {Level} could not be saved to the database. It applies until the next start; choose it again once the database accepts changes.", level);
            }
        }
    }
}
