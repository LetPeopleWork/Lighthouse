using Lighthouse.Backend.Platform.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Platform.Logging
{
    public class LogLevelSettingTest
    {
        private Mock<ILogConfiguration> logConfiguration;
        private Mock<ILogLevelStore> store;

        [SetUp]
        public void SetUp()
        {
            logConfiguration = new Mock<ILogConfiguration>();
            logConfiguration.Setup(configuration => configuration.Supports("Debug")).Returns(true);
            store = new Mock<ILogLevelStore>();
            store.Setup(levels => levels.Read()).Throws(new InvalidOperationException("The database is busy."));
        }

        [Test]
        public void UseSavedLevel_TheSavedLevelCannotBeRead_DoesNotSaveTheConfiguredLevelOverIt()
        {
            CreateSubjectWithConfiguredLevel("Debug").UseSavedLevel();

            store.Verify(levels => levels.Save(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public void UseSavedLevel_TheSavedLevelCannotBeRead_AppliesTheConfiguredLevel()
        {
            CreateSubjectWithConfiguredLevel("Debug").UseSavedLevel();

            logConfiguration.Verify(configuration => configuration.SetLogLevel("Debug"), Times.Once);
        }

        private LogLevelSetting CreateSubjectWithConfiguredLevel(string level)
        {
            var configured = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Serilog:MinimumLevel:Default"] = level })
                .Build();

            return new LogLevelSetting(logConfiguration.Object, store.Object, configured, NullLogger<LogLevelSetting>.Instance);
        }
    }
}
