using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// The one row that numbers new units on every level, so a number names one unit whatever its level. A number once
    /// taken is never given back, not even when the insert that took it is refused.
    /// </summary>
    public sealed class UnitCounter
    {
        public const string TableName = "UnitCounter";

        private const int TheOnlyRow = 1;

        private const string TakeTheNextNumber = """UPDATE "UnitCounter" SET "Next" = "Next" + 1 WHERE "Id" = 1 RETURNING "Next" - 1""";

        public int Id { get; private set; } = TheOnlyRow;

        /// <summary>The number the next unit takes.</summary>
        public int Next { get; private set; } = 1;

        /// <summary>
        /// Takes the next number in one statement on the context's own connection and transaction, so two writers never
        /// read the same value. A database without SQL keeps the row in the context and moves it there.
        /// </summary>
        public static Task<int> TakeNext(DbContext context, CancellationToken cancellationToken)
            => context.Database.IsRelational()
                ? TakeNextInOneStatement(context, cancellationToken)
                : TakeNextInTheContext(context, cancellationToken);

        private static async Task<int> TakeNextInOneStatement(DbContext context, CancellationToken cancellationToken)
        {
            var connection = context.Database.GetDbConnection();
            var openedHere = connection.State != System.Data.ConnectionState.Open;
            if (openedHere)
            {
                await context.Database.OpenConnectionAsync(cancellationToken);
            }

            try
            {
                await using var command = connection.CreateCommand();
                command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
                command.CommandText = TakeTheNextNumber;
                return NumberFrom(await command.ExecuteScalarAsync(cancellationToken));
            }
            finally
            {
                if (openedHere)
                {
                    await context.Database.CloseConnectionAsync();
                }
            }
        }

        private static int NumberFrom(object? taken)
            => taken is null or DBNull
                ? throw new InvalidOperationException($"No unit number could be taken: the {TableName} table has no row {TheOnlyRow}. The migration that creates the Units table writes it; restore the database from the backup taken before the upgrade and start again so the migration runs.")
                : Convert.ToInt32(taken, System.Globalization.CultureInfo.InvariantCulture);

        private static async Task<int> TakeNextInTheContext(DbContext context, CancellationToken cancellationToken)
        {
            var counters = context.Set<UnitCounter>();
            var counter = counters.Local.FirstOrDefault() ?? await counters.FindAsync([TheOnlyRow], cancellationToken);
            if (counter is null)
            {
                counter = new UnitCounter();
                counters.Add(counter);
            }

            return counter.Next++;
        }
    }
}
