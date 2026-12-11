using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Startup;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// The store reads a Portfolio's default-size guess from its own record, or from the Portfolio's columns while it
    /// has none, stages a change into the record and never into the columns, and refuses a Portfolio that is not
    /// stored. The seeder gives every Portfolio a record with its columns' values, and a record whose columns a
    /// rolled-back release changed takes them.
    /// </summary>
    [TestFixture]
    public class DefaultSizeGuessStoreTest
    {
        private static readonly DefaultSizeGuessValues WhatTheColumnsHold = new(7, true, 45, 70, ["Analysis"]);

        private static readonly DefaultSizeGuessValues WhatASaveAsksFor = new(11, false, 30, 95, ["New", "Ready"]);

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private async Task<int> AStoredPortfolio(string name, DefaultSizeGuessValues columns)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            var portfolio = new Portfolio { Name = name, WorkTrackingSystemConnectionId = connection.Id };
            WriteTheColumns(portfolio, columns);
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();
            return portfolio.Id;
        }

        private static void WriteTheColumns(Portfolio portfolio, DefaultSizeGuessValues values)
        {
            portfolio.DefaultAmountOfWorkItemsPerFeature = values.DefaultAmountOfWorkItemsPerFeature;
            portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems = values.UsePercentileToCalculateDefaultAmountOfWorkItems;
            portfolio.PercentileHistoryInDays = values.PercentileHistoryInDays;
            portfolio.DefaultWorkItemPercentile = values.DefaultWorkItemPercentile;
            portfolio.OverrideRealChildCountStates = [.. values.OverrideRealChildCountStates];
        }

        private async Task WhenThePreviousReleaseWritesTheColumnsOf(int portfolio, DefaultSizeGuessValues values)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            WriteTheColumns(await context.Portfolios.SingleAsync(candidate => candidate.Id == portfolio), values);
            await context.SaveChangesAsync();
        }

        private async Task Staged(int portfolio, DefaultSizeGuessValues values)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await new DefaultSizeGuessStore(context).Stage(UnitId.ForPortfolio(portfolio), values, CancellationToken.None);
            await context.SaveChangesAsync();
        }

        private async Task Seeded()
        {
            using var scope = harness.NewScope();
            await new DefaultSizeGuessSeeder(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).Seed();
        }

        private async Task<DefaultSizeGuessValues> TheGuessOf(int portfolio)
        {
            using var scope = harness.NewScope();
            return await new DefaultSizeGuessStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).For(UnitId.ForPortfolio(portfolio), CancellationToken.None);
        }

        private async Task<IReadOnlyList<int>> ThePortfoliosWithARecord()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<DefaultSizeGuess>().Select(guess => guess.PortfolioId).OrderBy(id => id).ToListAsync();
        }

        private async Task<DefaultSizeGuessValues> TheColumnsOf(int portfolio)
        {
            using var scope = harness.NewScope();
            var stored = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.AsNoTracking().SingleAsync(candidate => candidate.Id == portfolio);
            return new(stored.DefaultAmountOfWorkItemsPerFeature, stored.UsePercentileToCalculateDefaultAmountOfWorkItems, stored.PercentileHistoryInDays,
                stored.DefaultWorkItemPercentile, [.. stored.OverrideRealChildCountStates]);
        }

        private static string Describe(DefaultSizeGuessValues values)
            => $"{values.DefaultAmountOfWorkItemsPerFeature}/{values.UsePercentileToCalculateDefaultAmountOfWorkItems}/{values.PercentileHistoryInDays}/{values.DefaultWorkItemPercentile}/[{string.Join(",", values.OverrideRealChildCountStates)}]";

        [Test]
        public async Task A_Portfolio_without_a_record_answers_its_columns_and_gets_no_record_from_being_read()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);

            var guess = await TheGuessOf(roadmap);

            var records = await ThePortfoliosWithARecord();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Describe(guess), Is.EqualTo(Describe(WhatTheColumnsHold)));
                Assert.That(records, Is.Empty);
            }
        }

        [Test]
        public async Task Staging_for_a_Portfolio_without_a_record_writes_a_record_with_every_value_and_leaves_the_columns()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);

            await Staged(roadmap, WhatASaveAsksFor);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ThePortfoliosWithARecord(), Is.EqualTo(new[] { roadmap }));
                Assert.That(Describe(await TheGuessOf(roadmap)), Is.EqualTo(Describe(WhatASaveAsksFor)));
                Assert.That(Describe(await TheColumnsOf(roadmap)), Is.EqualTo(Describe(WhatTheColumnsHold)));
            }
        }

        [Test]
        public async Task Staging_for_a_Portfolio_with_a_record_replaces_the_records_values_and_the_record_wins_over_the_columns()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            await Staged(roadmap, WhatTheColumnsHold);

            await Staged(roadmap, WhatASaveAsksFor);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ThePortfoliosWithARecord(), Is.EqualTo(new[] { roadmap }));
                Assert.That(Describe(await TheGuessOf(roadmap)), Is.EqualTo(Describe(WhatASaveAsksFor)));
            }
        }

        [Test]
        public async Task Reading_or_staging_for_a_Portfolio_that_is_not_stored_is_refused_with_its_number_and_where_to_find_one()
        {
            var read = await Assert.ThrowsAsync<InvalidOperationException>(() => TheGuessOf(4242));
            var staged = await Assert.ThrowsAsync<InvalidOperationException>(() => Staged(4242, WhatASaveAsksFor));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read!.Message, Does.Contain("can be read").And.Contain("no Portfolio 4242 is stored").And.Contain("GET /api/latest/portfolios"));
                Assert.That(staged!.Message, Does.Contain("can be staged").And.Contain("no Portfolio 4242 is stored"));
            }

            Assert.That(await ThePortfoliosWithARecord(), Is.Empty);
        }

        [Test]
        public async Task A_new_Portfolio_staged_before_its_save_gets_a_record_under_the_id_the_save_gives_it()
        {
            await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            int created;
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var portfolio = new Portfolio { Name = "Checkout", WorkTrackingSystemConnectionId = context.WorkTrackingSystemConnections.First().Id };
                await new DefaultSizeGuessStore(context).StageForNewPortfolio(portfolio, WhatASaveAsksFor, CancellationToken.None);
                context.Portfolios.Add(portfolio);
                await context.SaveChangesAsync();
                created = portfolio.Id;
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ThePortfoliosWithARecord(), Is.EqualTo(new[] { created }));
                Assert.That(Describe(await TheGuessOf(created)), Is.EqualTo(Describe(WhatASaveAsksFor)));
            }
        }

        [Test]
        public async Task The_seeder_gives_every_Portfolio_without_a_record_one_with_its_columns()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            var checkout = await AStoredPortfolio("Checkout", WhatASaveAsksFor);

            await Seeded();
            await WhenThePreviousReleaseWritesTheColumnsOf(roadmap, WhatASaveAsksFor);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ThePortfoliosWithARecord(), Is.EqualTo(new[] { roadmap, checkout }.Order()));
                Assert.That(Describe(await TheGuessOf(roadmap)), Is.EqualTo(Describe(WhatTheColumnsHold)), "Roadmap's record does not hold the columns it was copied from.");
                Assert.That(Describe(await TheGuessOf(checkout)), Is.EqualTo(Describe(WhatASaveAsksFor)));
            }
        }

        [Test]
        public async Task The_seeder_makes_a_record_take_the_columns_a_rolled_back_release_changed()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            await Seeded();
            await WhenThePreviousReleaseWritesTheColumnsOf(roadmap, WhatASaveAsksFor);

            await Seeded();
            await WhenThePreviousReleaseWritesTheColumnsOf(roadmap, WhatTheColumnsHold);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ThePortfoliosWithARecord(), Is.EqualTo(new[] { roadmap }));
                Assert.That(Describe(await TheGuessOf(roadmap)), Is.EqualTo(Describe(WhatASaveAsksFor)));
            }
        }

        private async Task TheColumnGuessesTheSize(int portfolio, bool guessed)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            (await context.Portfolios.SingleAsync(candidate => candidate.Id == portfolio)).InfersDefaultFeatureSize = guessed;
            await context.SaveChangesAsync();
        }

        private async Task<DefaultSizeGuessValues> TheLoadedPortfoliosGuess(int portfolio)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var loaded = await context.Portfolios.AsNoTracking().SingleAsync(candidate => candidate.Id == portfolio);
            return await new DefaultSizeGuessStore(context).For(loaded, CancellationToken.None);
        }

        private async Task<DefaultSizeGuessValues> StagedWith(int portfolio, GuessedSizeUpdate guessed)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var held = await new DefaultSizeGuessStore(context).Stage(UnitId.ForPortfolio(portfolio), WhatASaveAsksFor, guessed, CancellationToken.None);
            await context.SaveChangesAsync();
            return held;
        }

        [Test]
        public async Task A_loaded_Portfolio_answers_its_record_when_it_has_one_and_its_columns_when_it_has_none()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            await TheColumnGuessesTheSize(roadmap, true);
            var checkout = await AStoredPortfolio("Checkout", WhatTheColumnsHold);
            await Staged(checkout, WhatASaveAsksFor);

            var withoutRecord = await TheLoadedPortfoliosGuess(roadmap);
            var withRecord = await TheLoadedPortfoliosGuess(checkout);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Describe(withoutRecord), Is.EqualTo(Describe(WhatTheColumnsHold)));
                Assert.That(withoutRecord.InfersDefaultFeatureSize, Is.True);
                Assert.That(Describe(withRecord), Is.EqualTo(Describe(WhatASaveAsksFor)));
                Assert.That(withRecord.InfersDefaultFeatureSize, Is.False);
            }
        }

        [Test]
        public async Task Every_Portfolio_is_answered_in_one_read_from_its_record_or_else_from_its_columns()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            await TheColumnGuessesTheSize(roadmap, true);
            var checkout = await AStoredPortfolio("Checkout", WhatTheColumnsHold);
            await Staged(checkout, WhatASaveAsksFor);

            using var scope = harness.NewScope();
            var all = await new DefaultSizeGuessStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).All(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(all.Keys, Is.EquivalentTo(new[] { UnitId.ForPortfolio(roadmap), UnitId.ForPortfolio(checkout) }));
                Assert.That(Describe(all[UnitId.ForPortfolio(roadmap)]), Is.EqualTo(Describe(WhatTheColumnsHold)));
                Assert.That(all[UnitId.ForPortfolio(roadmap)].InfersDefaultFeatureSize, Is.True);
                Assert.That(Describe(all[UnitId.ForPortfolio(checkout)]), Is.EqualTo(Describe(WhatASaveAsksFor)));
            }
        }

        [Test]
        public async Task Setting_whether_the_size_is_guessed_changes_it_in_a_record_and_keeping_it_leaves_it_as_the_record_holds_it()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            await Staged(roadmap, WhatTheColumnsHold);

            var set = await StagedWith(roadmap, new GuessedSizeUpdate.Set(true));
            var afterSet = await TheGuessOf(roadmap);
            var kept = await StagedWith(roadmap, new GuessedSizeUpdate.Keep());
            var afterKeep = await TheGuessOf(roadmap);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(set.InfersDefaultFeatureSize, Is.True);
                Assert.That(afterSet.InfersDefaultFeatureSize, Is.True);
                Assert.That(kept.InfersDefaultFeatureSize, Is.True);
                Assert.That(afterKeep.InfersDefaultFeatureSize, Is.True);
                Assert.That(Describe(kept), Is.EqualTo(Describe(WhatASaveAsksFor)));
            }
        }

        [Test]
        public async Task A_first_save_keeps_the_columns_answer_to_whether_the_size_is_guessed_or_sets_it()
        {
            var roadmap = await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            await TheColumnGuessesTheSize(roadmap, true);
            var checkout = await AStoredPortfolio("Checkout", WhatTheColumnsHold);
            await TheColumnGuessesTheSize(checkout, true);

            var kept = await StagedWith(roadmap, new GuessedSizeUpdate.Keep());
            var set = await StagedWith(checkout, new GuessedSizeUpdate.Set(false));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(kept.InfersDefaultFeatureSize, Is.True);
                Assert.That((await TheGuessOf(roadmap)).InfersDefaultFeatureSize, Is.True);
                Assert.That(set.InfersDefaultFeatureSize, Is.False);
                Assert.That((await TheGuessOf(checkout)).InfersDefaultFeatureSize, Is.False);
            }
        }

        [Test]
        public async Task A_new_Portfolio_staged_from_its_columns_gets_a_record_holding_them_with_whether_the_size_is_guessed()
        {
            await AStoredPortfolio("Roadmap", WhatTheColumnsHold);
            int created;
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var portfolio = new Portfolio { Name = "Checkout", WorkTrackingSystemConnectionId = context.WorkTrackingSystemConnections.First().Id, InfersDefaultFeatureSize = true };
                WriteTheColumns(portfolio, WhatASaveAsksFor);
                await new DefaultSizeGuessStore(context).StageForNewPortfolioFromItsColumns(portfolio, CancellationToken.None);
                context.Portfolios.Add(portfolio);
                await context.SaveChangesAsync();
                created = portfolio.Id;
            }

            var guess = await TheGuessOf(created);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await ThePortfoliosWithARecord(), Is.EqualTo(new[] { created }));
                Assert.That(Describe(guess), Is.EqualTo(Describe(WhatASaveAsksFor)));
                Assert.That(guess.InfersDefaultFeatureSize, Is.True);
            }
        }
    }
}
