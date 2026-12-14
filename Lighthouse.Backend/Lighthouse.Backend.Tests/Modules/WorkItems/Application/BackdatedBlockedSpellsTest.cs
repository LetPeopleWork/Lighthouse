using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    [TestFixture]
    public class BackdatedBlockedSpellsTest
    {
        private static readonly DateTime Earlier = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Later = new(2026, 3, 8, 0, 0, 0, DateTimeKind.Utc);

        private DbContextOptions<LighthouseAppContext> options = null!;

        [SetUp]
        public void SetUp()
        {
            options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
        }

        [Test]
        public async Task AFeatureWithNoOpenSpell_GetsOneForThatUpperUnitOnItsLevel()
        {
            await Record(spells => spells.RecordForPortfolio(new UnitId(LevelId.FromNumber(3), 7), [(101, Earlier)]));

            using var context = CreateContext();
            var stored = context.FeatureBlockedTransitions.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.PortfolioId, Is.EqualTo(7));
                Assert.That(stored.PortfolioLevelId, Is.EqualTo(3));
                Assert.That(stored.FeatureId, Is.EqualTo(101));
                Assert.That(stored.EnteredAt, Is.EqualTo(Earlier));
                Assert.That(stored.LeftAt, Is.Null);
            }
        }

        [Test]
        public async Task AFeatureWithAnOpenSpell_HasThatSpellMoved()
        {
            await Record(spells => spells.RecordForPortfolio(UnitId.ForPortfolio(7), [(101, Later)]));

            await Record(spells => spells.RecordForPortfolio(UnitId.ForPortfolio(7), [(101, Earlier)]));

            using var context = CreateContext();
            Assert.That(context.FeatureBlockedTransitions.Select(spell => spell.EnteredAt).ToList(), Is.EqualTo(new[] { Earlier }));
        }

        [Test]
        public async Task AWorkItemWithAnOpenSpell_HasThatSpellMoved()
        {
            await Record(spells => spells.RecordForTeam([(101, Later)]));

            await Record(spells => spells.RecordForTeam([(101, Earlier)]));

            using var context = CreateContext();
            Assert.That(context.WorkItemBlockedTransitions.Select(spell => spell.EnteredAt).ToList(), Is.EqualTo(new[] { Earlier }));
        }

        private async Task Record(Func<BackdatedBlockedSpells, Task> record)
        {
            using var context = CreateContext();
            await record(new BackdatedBlockedSpells(
                new WorkItemBlockedTransitionRepository(context, Mock.Of<ILogger<WorkItemBlockedTransitionRepository>>()),
                new FeatureBlockedTransitionRepository(context, Mock.Of<ILogger<FeatureBlockedTransitionRepository>>())));
        }

        private LighthouseAppContext CreateContext()
            => new(options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());
    }
}
