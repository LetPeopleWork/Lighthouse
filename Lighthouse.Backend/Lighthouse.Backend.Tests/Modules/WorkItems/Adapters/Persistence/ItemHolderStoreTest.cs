using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// An upper unit takes an item only while nobody holds it and lets go only of an item it holds, one item at a time.
    /// An item the context already loaded answers its new holder at once.
    /// </summary>
    public class ItemHolderStoreTest : RepositoryAdapterFixture
    {
        private Portfolio atlas = null!;

        private Portfolio borealis = null!;

        private Feature first = null!;

        private Feature second = null!;

        [SetUp]
        public async Task StoreTwoUpperUnitsAndTwoItemsNobodyHolds()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            atlas = new Portfolio { Name = "Atlas", StoredOn = connection };
            borealis = new Portfolio { Name = "Borealis", StoredOn = connection };
            first = new Feature { ReferenceId = "F-1", Name = "F-1", Order = "1" };
            second = new Feature { ReferenceId = "F-2", Name = "F-2", Order = "2" };
            DatabaseContext.Portfolios.AddRange(atlas, borealis);
            DatabaseContext.Features.AddRange(first, second);
            await DatabaseContext.SaveChangesAsync();
        }

        [Test]
        public async Task An_item_nobody_holds_goes_to_the_upper_unit_that_takes_it_and_no_other_item_does()
        {
            var taken = await new ItemHolderStore(AFreshContext()).TakeIfUnheld(first.Id, atlas.Id, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(taken, Is.True);
                Assert.That(StoredHolderOf(first), Is.EqualTo(atlas.Id));
                Assert.That(StoredHolderOf(second), Is.Null);
            }
        }

        [Test]
        public async Task An_item_another_upper_unit_holds_stays_with_that_unit()
        {
            await Holds(borealis, first);
            await Holds(atlas, second);

            var taken = await new ItemHolderStore(AFreshContext()).TakeIfUnheld(first.Id, atlas.Id, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(taken, Is.False, "Atlas holds another item, but not this one.");
                Assert.That(StoredHolderOf(first), Is.EqualTo(borealis.Id));
            }
        }

        [Test]
        public async Task Taking_an_item_the_upper_unit_holds_already_answers_that_it_holds_it()
        {
            await Holds(atlas, first);

            Assert.That(await new ItemHolderStore(AFreshContext()).TakeIfUnheld(first.Id, atlas.Id, CancellationToken.None), Is.True);
        }

        [Test]
        public async Task A_loaded_item_answers_the_holder_that_took_it_and_the_other_loaded_item_does_not_change()
        {
            var context = AFreshContext();
            var loaded = await context.Features.OrderBy(item => item.Id).ToListAsync();

            await new ItemHolderStore(context).TakeIfUnheld(first.Id, atlas.Id, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(loaded[0].HolderUnitId, Is.EqualTo(atlas.Id));
                Assert.That(loaded[0].IsHeldByAnotherUpperUnitThan(borealis.Id), Is.True);
                Assert.That(loaded[0].IsHeldByAnotherUpperUnitThan(atlas.Id), Is.False);
                Assert.That(loaded[1].HolderUnitId, Is.Null);
            }
        }

        [Test]
        public async Task The_holder_lets_go_of_one_item_and_keeps_the_other()
        {
            await Holds(atlas, first);
            await Holds(atlas, second);
            var context = AFreshContext();
            var loaded = await context.Features.SingleAsync(item => item.Id == first.Id);

            var released = await new ItemHolderStore(context).Release(first.Id, atlas.Id, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(released, Is.True);
                Assert.That(loaded.HolderUnitId, Is.Null, "The loaded item answers that nobody holds it.");
                Assert.That(StoredHolderOf(first), Is.Null);
                Assert.That(StoredHolderOf(second), Is.EqualTo(atlas.Id));
            }
        }

        [Test]
        public async Task An_upper_unit_cannot_let_go_of_an_item_another_unit_holds()
        {
            await Holds(borealis, first);

            var released = await new ItemHolderStore(AFreshContext()).Release(first.Id, atlas.Id, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(released, Is.False);
                Assert.That(StoredHolderOf(first), Is.EqualTo(borealis.Id));
            }
        }

        private async Task Holds(Portfolio upperUnit, Feature item)
            => Assert.That(await new ItemHolderStore(AFreshContext()).TakeIfUnheld(item.Id, upperUnit.Id, CancellationToken.None), Is.True);

        private int? StoredHolderOf(Feature item)
            => AFreshContext().Features.AsNoTracking().Single(stored => stored.Id == item.Id).HolderUnitId;
    }
}
