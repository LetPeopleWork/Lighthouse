// Goes into the test project of a throwaway worktree only; see throwaway-tests.sh.
// While tests run it writes down which test opened which database, which migrations ran on it, and the id by which the
// containers of this run can be told from those of any other run on the machine. It changes nothing the tests do.
#pragma warning disable

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Containers;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lighthouse.Backend.Tests.Examination
{
    internal static class Recorder
    {
        private static readonly object Turn = new();

        private static StreamWriter? events;

        [ModuleInitializer]
        internal static void Start()
        {
            if (Environment.GetEnvironmentVariable("EXAMINE_EVENTS") is not { Length: > 0 } file)
            {
                return;
            }

            events = new StreamWriter(file, append: true) { AutoFlush = true };
            Write("run", ResourceReaper.DefaultSessionId.ToString("D"));
            DiagnosticListener.AllListeners.Subscribe(new To<DiagnosticListener>(listener =>
            {
                if (listener.Name == "Microsoft.EntityFrameworkCore")
                {
                    listener.Subscribe(new To<KeyValuePair<string, object?>>(happened => Note(happened.Value)));
                }
            }));
        }

        private static void Note(object? happened)
        {
            if (happened is ConnectionEndEventData opened && opened.EventId.Id == RelationalEventId.ConnectionOpened.Id)
            {
                Write("open", NameOf(opened.Connection));
            }

            if (happened is not CommandExecutedEventData ran || !ran.Command.CommandText.Contains("__EFMigrationsHistory"))
            {
                return;
            }

            foreach (Match migration in Regex.Matches(ran.Command.CommandText, """INSERT INTO "__EFMigrationsHistory"[^;]*?VALUES \('(?<id>[^']+)'"""))
            {
                Write("up", NameOf(ran.Command.Connection!), migration.Groups["id"].Value);
            }

            foreach (Match migration in Regex.Matches(ran.Command.CommandText, """DELETE FROM "__EFMigrationsHistory"\s+WHERE "MigrationId" = '(?<id>[^']+)'"""))
            {
                Write("down", NameOf(ran.Command.Connection!), migration.Groups["id"].Value);
            }
        }

        private static string NameOf(System.Data.Common.DbConnection connection)
            => connection is Npgsql.NpgsqlConnection ? $"Postgres\t{connection.Database}" : $"SQLite\t{Path.GetFileName(connection.DataSource)}";

        private static void Write(string what, params string[] details)
        {
            var test = NUnit.Framework.TestContext.CurrentContext.Test;
            // Work inside a web host does not know which test asked for it; NUnit then makes up a test.
            var noTest = test.ClassName is null || test.ClassName.Contains("AdhocContext");
            var className = noTest ? "" : test.ClassName!;
            var name = noTest || test.MethodName is null ? "" : test.Name;
            lock (Turn)
            {
                events!.WriteLine(string.Join('\t', [what, Stopwatch.GetTimestamp().ToString(), className[(className.LastIndexOf('.') + 1)..], name.Replace('\t', ' ').Replace('\n', ' '), .. details]));
            }
        }

        private sealed class To<T>(Action<T> next) : IObserver<T>
        {
            public void OnNext(T value) => next(value);

            public void OnCompleted()
            {
            }

            public void OnError(Exception error)
            {
            }
        }
    }
}
