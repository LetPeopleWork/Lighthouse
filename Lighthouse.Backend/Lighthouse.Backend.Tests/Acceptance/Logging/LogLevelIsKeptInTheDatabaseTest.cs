using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Logging;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.Logging
{
    public class LogLevelIsKeptInTheDatabaseTest
    {
        private const string ConfiguredLevelKey = "Serilog:MinimumLevel:Default";

        // A later release has to find the level again, so the name it is saved under must not change.
        private const string SavedLevelKey = "Logging:Level";

        private ServicePortHarness harness = null!;

        private RecordedErrors errors = null!;

        private string? configuredLevel;

        [SetUp]
        public void SetUp()
        {
            configuredLevel = null;
            errors = new RecordedErrors();
            harness = new ServicePortHarness(RegisterAnInstanceThatCannotWriteItsSettingsFile);
        }

        [TearDown]
        public void TearDown()
        {
            harness.Dispose();
            errors.Dispose();
        }

        [Test]
        public void A_changed_level_applies_at_once_without_an_error_and_is_still_in_force_after_a_restart()
        {
            configuredLevel = "Information";
            var instance = Start();

            var answer = ChangeLevel(instance, "Warning");
            var levelAtOnce = LevelOf(instance);
            var levelAfterARestart = LevelOf(Start());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<OkResult>());
                Assert.That(levelAtOnce, Is.EqualTo("Warning"), "the chosen level applies without a restart");
                Assert.That(errors.Messages, Is.Empty, "a settings file that cannot be written is no longer an obstacle");
                Assert.That(levelAfterARestart, Is.EqualTo("Warning"), "the chosen level is kept, and wins over the configured one");
            }
        }

        [Test]
        public void A_configured_level_is_taken_over_once_and_later_changes_to_the_configuration_are_ignored()
        {
            configuredLevel = "Debug";
            var levelOfTheFirstStart = LevelOf(Start());

            configuredLevel = "Error";
            var levelAfterARestart = LevelOf(Start());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(levelOfTheFirstStart, Is.EqualTo("Debug"), "an instance that had a level configured keeps it");
                Assert.That(levelAfterARestart, Is.EqualTo("Debug"), "once taken over, the kept level decides");
            }
        }

        [TestCase(null)]
        [TestCase("Loud")]
        public void An_instance_with_no_usable_level_anywhere_runs_at_warning(string? configured)
        {
            configuredLevel = configured;

            var level = LevelOf(Start());

            Assert.That(level, Is.EqualTo("Warning"));
        }

        [Test]
        public void A_kept_level_that_names_no_level_gives_way_to_the_configured_one()
        {
            GivenASavedLevel("Loud");
            configuredLevel = "Debug";

            var level = LevelOf(Start());

            Assert.That(level, Is.EqualTo("Debug"));
        }

        [Test]
        public void A_database_that_cannot_be_written_is_reported_and_the_level_still_applies()
        {
            GivenADatabaseThatCannotBeWritten();
            configuredLevel = "Debug";

            var instance = Start();
            var levelAfterTheStart = LevelOf(instance);
            var errorsOfTheStart = errors.TakeAll();
            var answer = ChangeLevel(instance, "Error");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(levelAfterTheStart, Is.EqualTo("Debug"), "a level that cannot be kept still applies");
                Assert.That(errorsOfTheStart, Is.Not.Empty, "the failed take-over is reported");
                Assert.That(answer, Is.InstanceOf<OkResult>());
                Assert.That(LevelOf(instance), Is.EqualTo("Error"), "a failed save does not undo the change");
                Assert.That(errors.Messages, Is.Not.Empty, "the failed save is reported");
            }
        }

        [Test]
        public void A_database_that_cannot_be_read_is_reported_and_stops_neither_the_start_nor_a_change()
        {
            GivenADatabaseThatCannotBeRead();

            var instance = Start();
            var errorsOfTheStart = errors.TakeAll();
            var answer = ChangeLevel(instance, "Error");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(errorsOfTheStart, Is.Not.Empty, "the failed read is reported");
                Assert.That(answer, Is.InstanceOf<OkResult>());
                Assert.That(LevelOf(instance), Is.EqualTo("Error"), "a failed save does not undo the change");
                Assert.That(errors.Messages, Is.Not.Empty, "the failed save is reported");
            }
        }

        private void RegisterAnInstanceThatCannotWriteItsSettingsFile(IServiceCollection services)
        {
            var fileSystem = new Mock<IFileSystemService>();
            fileSystem.Setup(files => files.FileExists(It.IsAny<string>())).Returns(true);
            fileSystem.Setup(files => files.ReadAllText(It.IsAny<string>()))
                .Returns("""{ "Serilog": { "MinimumLevel": { "Default": "Information" } } }""");
            fileSystem.Setup(files => files.WriteAllText(It.IsAny<string>(), It.IsAny<string>()))
                .Throws(new UnauthorizedAccessException("Access to the path is denied."));

            services.AddLogging(logging => logging.AddProvider(errors));
            services.AddSingleton(fileSystem.Object);
            // One scope stands for one run of Lighthouse, so a new scope reads the configuration and the
            // database afresh, as a restart does.
            services.AddScoped<IConfiguration>(_ => new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { [ConfiguredLevelKey] = configuredLevel })
                .Build());
            services.AddScoped<ILogConfiguration, SerilogLogConfiguration>();
            services.AddLogLevelSetting();
        }

        private void GivenASavedLevel(string level)
            => InTheDatabase(context =>
            {
                context.AppSettings.Add(new AppSetting { Key = SavedLevelKey, Value = level });
                context.SaveChanges();
            });

        // The real database is broken, not replaced, so Lighthouse meets the failure an installation would.
        private void GivenADatabaseThatCannotBeWritten()
            => InTheDatabase(context =>
            {
                context.Database.ExecuteSqlRaw("CREATE TRIGGER NoNewSetting BEFORE INSERT ON AppSettings BEGIN SELECT RAISE(ABORT, 'read only'); END");
                context.Database.ExecuteSqlRaw("CREATE TRIGGER NoChangedSetting BEFORE UPDATE ON AppSettings BEGIN SELECT RAISE(ABORT, 'read only'); END");
            });

        private void GivenADatabaseThatCannotBeRead()
            => InTheDatabase(context => context.Database.ExecuteSqlRaw("DROP TABLE AppSettings"));

        private IServiceProvider Start()
        {
            var instance = harness.NewScope().ServiceProvider;
            instance.GetRequiredService<ILogLevelSetting>().UseSavedLevel();
            return instance;
        }

        private static ActionResult ChangeLevel(IServiceProvider instance, string level)
            => LogsOf(instance).SetLogLevel(new LogsController.LogLevelDto { Level = level });

        private static string? LevelOf(IServiceProvider instance)
            => (LogsOf(instance).GetLogLevel().Result as OkObjectResult)?.Value as string;

        private static LogsController LogsOf(IServiceProvider instance)
            => new(
                instance.GetRequiredService<ILogConfiguration>(),
                instance.GetRequiredService<ILogLevelSetting>(),
                Mock.Of<IRecentProblemsReport>(),
                instance.GetRequiredService<ILighthouseClock>(),
                instance.GetRequiredService<ILogger<LogsController>>());

        private void InTheDatabase(Action<LighthouseAppContext> arrange)
        {
            using var scope = harness.NewScope();
            arrange(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        // Only what Lighthouse itself reports counts: the database library writes its own entry for a failed
        // statement, and that one would pass for Lighthouse saying so.
        private sealed class RecordedErrors : ILoggerProvider, ILogger
        {
            private readonly List<string> messages = [];

            public IReadOnlyList<string> Messages => messages;

            public string[] TakeAll()
            {
                string[] taken = [.. messages];
                messages.Clear();
                return taken;
            }

            public ILogger CreateLogger(string categoryName)
                => categoryName.StartsWith("Lighthouse", StringComparison.Ordinal)
                    ? this
                    : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    messages.Add(formatter(state, exception));
                }
            }

            public void Dispose()
            {
                // The entries are held in memory only, so there is nothing to release.
            }
        }
    }
}
