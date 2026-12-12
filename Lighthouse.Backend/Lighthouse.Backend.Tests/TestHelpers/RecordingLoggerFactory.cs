using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Stands in for the host's logger factory, so every ILogger&lt;T&gt; of the application writes to one record.
    /// A test that swaps the loggers of named classes one by one stops hearing a class the moment its code moves
    /// to a class it did not name, and a "nothing was warned" assertion then passes without listening.
    /// Only categories under the given prefix are kept: the framework's own warnings are not what an
    /// administrator of the refresh is told about.
    /// </summary>
    public sealed class RecordingLoggerFactory(string categoryPrefix) : ILoggerFactory
    {
        private readonly List<string> warnings = [];
        private readonly Lock gate = new();

        public IReadOnlyList<string> Warnings
        {
            get
            {
                lock (gate)
                {
                    return [.. warnings];
                }
            }
        }

        public ILogger CreateLogger(string categoryName)
            => categoryName.StartsWith(categoryPrefix, StringComparison.Ordinal) ? new Recording(this) : NothingIsRecorded.Instance;

        public void AddProvider(ILoggerProvider provider)
        {
            // Every logger this factory hands out writes to its own record, so a provider has nothing to add.
        }

        public void Dispose()
        {
            // The record outlives the host on purpose: the test reads it after the host is gone.
        }

        private void Keep(LogLevel level, string message)
        {
            if (level < LogLevel.Warning)
            {
                return;
            }

            lock (gate)
            {
                warnings.Add(message);
            }
        }

        private sealed class Recording(RecordingLoggerFactory record) : ILogger
        {
            public IDisposable BeginScope<TState>(TState state) where TState : notnull => NothingIsHeld.Instance;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                ArgumentNullException.ThrowIfNull(formatter);

                record.Keep(logLevel, formatter(state, exception));
            }
        }

        private sealed class NothingIsRecorded : ILogger
        {
            public static readonly NothingIsRecorded Instance = new();

            public IDisposable BeginScope<TState>(TState state) where TState : notnull => NothingIsHeld.Instance;

            public bool IsEnabled(LogLevel logLevel) => false;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                // A category outside the prefix is not part of what the test listens to.
            }
        }
    }
}
