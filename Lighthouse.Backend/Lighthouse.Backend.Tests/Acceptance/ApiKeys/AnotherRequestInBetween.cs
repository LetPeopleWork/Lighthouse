using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// Runs one whole other request at the worst moment for the one being served: right after it first read the stored
    /// keys, and before it does anything with them.
    /// </summary>
    internal sealed class AnotherRequestInBetween : DbCommandInterceptor
    {
        private Func<Task>? theOtherRequest;

        public bool HasRun { get; private set; }

        public void RunsAfterTheNextReadOfTheKeys(Func<Task> request) => theOtherRequest = request;

        public override InterceptionResult DataReaderClosing(DbCommand command, DataReaderClosingEventData eventData, InterceptionResult result)
        {
            RunTheOtherRequestAfter(command).GetAwaiter().GetResult();
            return result;
        }

        public override async ValueTask<InterceptionResult> DataReaderClosingAsync(DbCommand command, DataReaderClosingEventData eventData, InterceptionResult result)
        {
            await RunTheOtherRequestAfter(command);
            return result;
        }

        private async Task RunTheOtherRequestAfter(DbCommand command)
        {
            var readsTheKeys = command.CommandText.StartsWith("SELECT", StringComparison.Ordinal) && command.CommandText.Contains("\"ApiKeys\"", StringComparison.Ordinal);
            if (!readsTheKeys || theOtherRequest is not { } request)
            {
                return;
            }

            // Forgotten first, because the other request reads the keys too.
            theOtherRequest = null;
            await request();
            HasRun = true;
        }
    }
}
