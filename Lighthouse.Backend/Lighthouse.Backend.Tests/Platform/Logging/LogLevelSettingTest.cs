using Lighthouse.Backend.Platform.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Platform.Logging
{
    public class LogLevelSettingTest
    {
        [Test]
        public void UseSavedLevel_TheSavedLevelCannotBeRead_DoesNotSaveTheConfiguredLevelOverIt()
        {
            var logConfiguration = new Mock<ILogConfiguration>();
            logConfiguration.Setup(configuration => configuration.SupportedLogLevels).Returns(["Debug"]);
            var store = new Mock<ILogLevelStore>();
            store.Setup(levels => levels.Read()).Throws(new InvalidOperationException("The database is busy."));
            var configured = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Serilog:MinimumLevel:Default"] = "Debug" })
                .Build();

            new LogLevelSetting(logConfiguration.Object, store.Object, configured, NullLogger<LogLevelSetting>.Instance).UseSavedLevel();

            store.Verify(levels => levels.Save(It.IsAny<string>()), Times.Never);
        }
    }
}
