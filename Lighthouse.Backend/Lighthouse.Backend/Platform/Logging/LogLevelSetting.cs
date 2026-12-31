namespace Lighthouse.Backend.Platform.Logging
{
    public class LogLevelSetting(ILogConfiguration logConfiguration, IConfigFileUpdater configFileUpdater, IConfiguration configuration) : ILogLevelSetting
    {
        private const string ConfigurationKeyPath = "Serilog:MinimumLevel:Default";

        public void Change(string level)
        {
            logConfiguration.SetLogLevel(level);
            configFileUpdater.UpdateConfigFile(ConfigurationKeyPath, logConfiguration.CurrentLogLevel);
        }

        public void UseSavedLevel()
        {
            logConfiguration.SetLogLevel(configuration[ConfigurationKeyPath] ?? "");
        }
    }
}
