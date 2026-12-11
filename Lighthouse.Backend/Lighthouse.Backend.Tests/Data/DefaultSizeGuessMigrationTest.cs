using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A Portfolio that guesses the size of a Feature keeps guessing on the first start after the upgrade, because the
    /// migration copies the answer of the Portfolio's own column into the guess it already has.
    /// </summary>
    [TestFixture]
    public class DefaultSizeGuessMigrationTest
    {
        [Test]
        public void AGuessThatAlreadyExistsTakesWhetherItsPortfolioGuessesTheSize()
        {
            using var database = new SqliteConnection("Data Source=:memory:");
            database.Open();
            Run(database, """
                CREATE TABLE "Portfolios" ("Id" INTEGER NOT NULL PRIMARY KEY, "InfersDefaultFeatureSize" INTEGER NOT NULL);
                CREATE TABLE "DefaultSizeGuesses" ("PortfolioId" INTEGER NOT NULL PRIMARY KEY);
                INSERT INTO "Portfolios" VALUES (1, 1), (2, 0);
                INSERT INTO "DefaultSizeGuesses" VALUES (1), (2), (3);
                """);

            foreach (var operation in new Lighthouse.Backend.Migrations._20261211201611_AddInfersDefaultFeatureSizeToDefaultSizeGuesses().UpOperations)
            {
                Run(database, operation switch
                {
                    AddColumnOperation => """ALTER TABLE "DefaultSizeGuesses" ADD "InfersDefaultFeatureSize" INTEGER NOT NULL DEFAULT 0""",
                    SqlOperation sql => sql.Sql,
                    _ => throw new InvalidOperationException($"The migration holds a step this test does not know: {operation.GetType().Name}."),
                });
            }

            using var read = database.CreateCommand();
            read.CommandText = """SELECT "PortfolioId", "InfersDefaultFeatureSize" FROM "DefaultSizeGuesses" ORDER BY "PortfolioId" """;
            using var rows = read.ExecuteReader();
            var guessed = new Dictionary<long, long>();
            while (rows.Read())
            {
                guessed[rows.GetInt64(0)] = rows.GetInt64(1);
            }

            using var scope = Assert.EnterMultipleScope();
            Assert.That(guessed[1], Is.EqualTo(1), "The Portfolio whose column says the size is guessed stopped guessing after the migration. The migration copies the column into the guess that exists.");
            Assert.That(guessed[2], Is.Zero, "The Portfolio whose column says the size is not guessed started guessing after the migration.");
            Assert.That(guessed[3], Is.Zero, "A guess whose Portfolio is not stored changed. The migration only copies from a Portfolio that exists.");
        }

        private static void Run(SqliteConnection database, string sql)
        {
            using var command = database.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
    }
}
