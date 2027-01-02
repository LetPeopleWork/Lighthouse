using Lighthouse.Backend.API;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Logging;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Platform.Logging;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Globalization;
using System.Reflection;

namespace Lighthouse.Backend.Tests.API
{
    public class LogsControllerTest
    {
        private Mock<ILogConfiguration> logConfigurationMock;
        private Mock<ILogLevelSetting> logLevelSettingMock;
        private Mock<IRecentProblemsReport> recentProblemsMock;
        private Mock<ILogger<LogsController>> loggerMock;
        private FakeLighthouseClock clock;

        [SetUp]
        public void Setup()
        {
            logConfigurationMock = new Mock<ILogConfiguration>();
            logLevelSettingMock = new Mock<ILogLevelSetting>();
            recentProblemsMock = new Mock<IRecentProblemsReport>();
            loggerMock = new Mock<ILogger<LogsController>>();
            clock = new FakeLighthouseClock(new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero));
        }

        [Test]
        public void EveryLogRoute_RequiresSystemAdmin()
        {
            var guard = typeof(LogsController).GetCustomAttribute<RbacGuardAttribute>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(guard?.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin), "the log names every Team, Portfolio and connection on the instance, so being signed in must not be enough to read it");
                Assert.That(guard?.Check, Is.True, "a guard that does not check lets every signed-in account download the log");
            }
        }

        [Test]
        public void GetLogLevel_ReturnsCurrentLogLevel()
        {
            var logLevel = "Warning";
            logConfigurationMock.SetupGet(x => x.CurrentLogLevel).Returns(logLevel);

            var subject = CreateSubject();

            var response = subject.GetLogLevel();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = response.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var actualLogLevel = okResult.Value as string;
                Assert.That(actualLogLevel, Is.EqualTo(logLevel));
            }
            ;
        }

        [Test]
        public void SetLogLevel_ChangesCurrentLogLevel()
        {
            var expectedLogLevel = "Warning";

            var subject = CreateSubject();

            var response = subject.SetLogLevel(new LogsController.LogLevelDto { Level = expectedLogLevel });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<OkResult>());

                var okResult = response as OkResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                logLevelSettingMock.Verify(x => x.Change(expectedLogLevel));
            }
            ;
        }

        [Test]
        public void SetLogLevel_ExceptionWhenChangingLogLevel_LogsErrorAndHandlesGracefully()
        {
            var expectedLogLevel = "Warning";
            logLevelSettingMock.Setup(x => x.Change(expectedLogLevel))
                .Throws(new Exception("Failed to set log level"));

            var subject = CreateSubject();

            var response = subject.SetLogLevel(new LogsController.LogLevelDto { Level = expectedLogLevel });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<OkResult>());

                var okResult = response as OkResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                logLevelSettingMock.Verify(x => x.Change(expectedLogLevel));
                loggerMock.Verify(
                    x => x.Log(
                        LogLevel.Error,
                        It.IsAny<EventId>(),
                        It.IsAny<It.IsAnyType>(),
                        It.IsAny<Exception>(),
                        It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                    Times.AtLeastOnce);
            }
          ;
        }

        [Test]
        public void GetSupportedLogLevel_SupportsReturnsAvailableLogLevels()
        {
            var expectedLogLevels = new[] { "Level 1", "Level 2", "Level 3" };
            logConfigurationMock.SetupGet(x => x.SupportedLogLevels).Returns(expectedLogLevels);

            var subject = CreateSubject();

            var response = subject.GetSupportedLogLevels();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = response.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var supportedLogLevels = okResult.Value as string[];
                Assert.That(supportedLogLevels, Is.EquivalentTo(expectedLogLevels));
            }
            ;
        }

        [Test]
        public void GetRecentProblems_AnswersWhatTheReportHolds()
        {
            var problems = new List<RecentProblem>
            {
                new(DateTimeOffset.UtcNow, "Error", "UpperUnitUpdater", "Something went wrong", "HttpRequestException"),
            };
            recentProblemsMock.Setup(x => x.MostRecentFirst()).Returns(problems);

            var subject = CreateSubject();

            var response = subject.GetRecentProblems();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = response.Result as OkObjectResult;
                Assert.That(okResult.Value, Is.EqualTo(problems));
            }
        }

        [Test]
        public void GetLogs_ReturnsLogsFromLogConfiguration()
        {
            var expectedLogs = @"
This is ten percent luck, twenty percent skill
Fifteen percent concentrated power of will
Five percent pleasure, fifty percent pain
And a hundred percent reason to remember the name (Mike!)
";
            logConfigurationMock.Setup(x => x.GetLogs()).Returns(expectedLogs);

            var subject = CreateSubject();

            var response = subject.GetLogs();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = response.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var logs = okResult.Value as string;
                Assert.That(logs, Is.EqualTo(expectedLogs));
            }
            ;
        }

        // Following the log means asking again every few seconds, so the caller can ask for
        // the end of the file rather than all of it.
        [Test]
        public void GetLogs_TailAsked_AsksTheLogConfigurationForThatTail()
        {
            logConfigurationMock.Setup(x => x.GetLogs(It.IsAny<int?>())).Returns("the tail");

            var subject = CreateSubject();

            subject.GetLogs(tailBytes: 4096);

            logConfigurationMock.Verify(x => x.GetLogs(4096));
        }

        /// <summary>
        /// The size of the read is chosen by whoever calls the endpoint, so it is bounded here rather
        /// than taken at face value: an administrator account is still an account, and a number arriving
        /// from a browser is still input.
        /// </summary>
        [Test]
        public void GetLogs_AnUnreasonableTailAsked_BoundsItBeforeReadingAnything()
        {
            logConfigurationMock.Setup(x => x.GetLogs(It.IsAny<int?>())).Returns("the tail");

            var subject = CreateSubject();

            subject.GetLogs(tailBytes: int.MaxValue);

            logConfigurationMock.Verify(x => x.GetLogs(It.Is<int?>(tail => tail <= 1024 * 1024)));
        }

        [Test]
        public void GetLogs_ANonsenseTailAsked_ReadsSomethingRatherThanNothing()
        {
            logConfigurationMock.Setup(x => x.GetLogs(It.IsAny<int?>())).Returns("the tail");

            var subject = CreateSubject();

            subject.GetLogs(tailBytes: -1);

            logConfigurationMock.Verify(x => x.GetLogs(It.Is<int?>(tail => tail >= 1)));
        }

        [TestCase("2026-07-15T23:30:00Z", "Lighthouse_Log_2026.07.16.txt")]
        [TestCase("2026-01-15T23:30:00Z", "Lighthouse_Log_2026.01.16.txt")]
        [TestCase("2026-07-15T12:00:00Z", "Lighthouse_Log_2026.07.15.txt")]
        public void DownloadAllLogs_AtTheUtcBoundary_IsNamedForTheInstanceDay(string instant, string expectedFileName)
        {
            var expectedLogs = @"
            This is ten percent luck, twenty percent skill
            Fifteen percent concentrated power of will
            Five percent pleasure, fifty percent pain
            And a hundred percent reason to remember the name (Mike!)
            ";
            clock = new FakeLighthouseClock(
                DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture),
                TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));

            logConfigurationMock.Setup(x => x.GetLogs()).Returns(expectedLogs);

            var subject = CreateSubject();

            var response = subject.DownloadLogs();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<FileContentResult>());

                var fileResult = response as FileContentResult;
                Assert.That(fileResult.ContentType, Is.EqualTo("text/plain"));
                Assert.That(fileResult.FileDownloadName, Is.EqualTo(expectedFileName));

                var logs = System.Text.Encoding.UTF8.GetString(fileResult.FileContents);
                Assert.That(logs, Is.EqualTo(expectedLogs));
            }
        }

        private LogsController CreateSubject()
        {
            return new LogsController(logConfigurationMock.Object, logLevelSettingMock.Object, recentProblemsMock.Object, clock, loggerMock.Object);
        }
    }
}
