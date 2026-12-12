using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Teams and Portfolios live in the Units table. The old Teams and Portfolios tables stay in the database only as a
    /// snapshot of the release before, which nothing reads or writes: a mapping or a statement on them would read units
    /// that no longer change, or write settings no one reads again. Only the migrations, which are separate projects,
    /// may name them.
    /// </summary>
    [TestFixture]
    public partial class NothingNamesTheOldUnitTablesArchUnitTest
    {
        private static readonly string[] TheOldTables = ["Teams", "Portfolios"];

        [Test]
        public void NoEntityIsMappedToTheOldUnitTables()
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite("Data Source=not-opened.db").Options;
            using var context = new LighthouseAppContext(options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());

            var mapped = context.GetService<IDesignTimeModel>().Model.GetEntityTypes()
                .Where(entity => TheOldTables.Contains(entity.GetTableName()))
                .Select(entity => $"{entity.ClrType.Name} is mapped to {entity.GetTableName()}")
                .ToList();

            Assert.That(mapped, Is.Empty,
                $"These entities are mapped to an old unit table: {string.Join("; ", mapped)}. Teams and Portfolios are rows of the Units table, keyed by level and number; "
                + "map the entity to Units (see ConfigureUnits in LighthouseAppContext) and leave the old tables to the migrations.");
        }

        [Test]
        public void NoStatementInTheProductionCodeNamesTheOldUnitTables()
        {
            var statements = ProductionSource.Files()
                .SelectMany(file => ProductionSource.WithoutComments(file.Source).Split('\n')
                    .Select((line, index) => (file.RelativePath, Line: index + 1, Text: line)))
                .Where(line => AStatementOnAnOldTable().IsMatch(line.Text))
                .Select(line => $"{line.RelativePath}:{line.Line}: {line.Text.Trim()}")
                .ToList();

            Assert.That(statements, Is.Empty,
                $"These lines name the old Teams or Portfolios table in SQL or a table mapping:{Environment.NewLine}{string.Join(Environment.NewLine, statements)}{Environment.NewLine}"
                + "The old tables are an unread snapshot of the release before. Query \"Units\" with its LevelId (1 for a Team, 2 for a Portfolio), or go through IUnitStore.");
        }

        [TestCase("SELECT \\\"Id\\\" FROM \\\"Teams\\\"")]
        [TestCase("INSERT INTO \"\"Portfolios\"\" (\"\"Id\"\") VALUES (1)")]
        [TestCase("UPDATE Teams SET Name = 'x'")]
        [TestCase("\"\"\"SELECT 1 FROM \"Teams\" LIMIT 1\"\"\",")]
        [TestCase("entity.ToTable(\"Portfolios\");")]
        public void TheRuleFindsAStatementOnAnOldTable(string line)
            => Assert.That(AStatementOnAnOldTable().IsMatch(line), Is.True,
                $"The rule did not find the old table in {line}, so it would pass over such a statement in the production code. Widen the pattern to the way the line quotes the table.");

        [TestCase("private static readonly OwnerWords TeamWords = new(\"Team\", \"Teams\");")]
        [TestCase("DefaultValue = \"Portfolios\",")]
        [TestCase("SELECT \\\"Id\\\" FROM \\\"Units\\\" WHERE \\\"LevelId\\\" = 2")]
        public void TheRuleLeavesTheWordsUsersReadAlone(string line)
            => Assert.That(AStatementOnAnOldTable().IsMatch(line), Is.False,
                $"The rule took {line} for a statement on an old table. Only an escaped quoted SQL name, a table, quoted or not, after FROM, JOIN, INTO, UPDATE or TABLE, or a ToTable mapping counts.");

        [GeneratedRegex("""ToTable\(\s*"(Teams|Portfolios)"|\\"(Teams|Portfolios)\\"|""(Teams|Portfolios)""|\b(FROM|JOIN|INTO|UPDATE|TABLE)\s+"?(Teams|Portfolios)\b""")]
        private static partial Regex AStatementOnAnOldTable();
    }
}
