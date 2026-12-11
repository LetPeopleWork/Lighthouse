using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class BlackoutEntitiesAreClosedTest
    {
        private static readonly Type[] PeriodConstructor = [typeof(DateOnly), typeof(DateOnly), typeof(string)];
        private static readonly Type[] RuleConstructor = [typeof(IEnumerable<DayOfWeek>), typeof(int), typeof(DateOnly), typeof(DateOnly?), typeof(string)];

        private static readonly string[] OpenSetters = ["OpenMadeUpPeriod.Start", "OpenMadeUpPeriod.Description"];
        private static readonly string[] OpenCollections = ["OpenMadeUpPeriod.Tags"];
        private static readonly string[] OpenConstructors = ["OpenMadeUpPeriod()"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp() => harness = new ServicePortHarness();

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public void ABlackoutPeriod_OffersNoPublicWayToSetItsStartItsEndOrItsDescription()
        {
            Assert.That(PublicSettersOtherThanId(typeof(BlackoutPeriod)), Is.Empty, SetterRefusalAdvice(typeof(BlackoutPeriod)));
        }

        [Test]
        public void ARecurringBlackoutRule_OffersNoPublicWayToSetItsWeekdaysItsIntervalItsStartItsEndOrItsDescription()
        {
            Assert.That(PublicSettersOtherThanId(typeof(RecurringBlackoutRule)), Is.Empty, SetterRefusalAdvice(typeof(RecurringBlackoutRule)));
        }

        [Test]
        public void ABlackoutPeriod_CanOnlyBeBuiltByGivingItsStartItsEndAndItsDescription()
        {
            Assert.That(PublicConstructorsOtherThan(typeof(BlackoutPeriod), PeriodConstructor), Is.Empty, ConstructorRefusalAdvice(typeof(BlackoutPeriod)));
        }

        [Test]
        public void ARecurringBlackoutRule_CanOnlyBeBuiltByGivingItsWeekdaysItsIntervalItsStartItsEndAndItsDescription()
        {
            Assert.That(PublicConstructorsOtherThan(typeof(RecurringBlackoutRule), RuleConstructor), Is.Empty, ConstructorRefusalAdvice(typeof(RecurringBlackoutRule)));
        }

        [TestCase(typeof(BlackoutPeriod))]
        [TestCase(typeof(RecurringBlackoutRule))]
        public void ABlackoutEntity_StillLetsTheStoreSetItsId(Type entity)
        {
            var id = entity.GetProperty(nameof(IEntity.Id), BindingFlags.Public | BindingFlags.Instance);

            Assert.That(id?.SetMethod?.IsPublic, Is.True, $"{entity.Name}.Id must keep its public setter: the stores assign it. Closing it breaks every caller that sets an id.");
        }

        [TestCase(typeof(BlackoutPeriod))]
        [TestCase(typeof(RecurringBlackoutRule))]
        public void ABlackoutEntity_HandsOutNoCollectionItsCallerCanChange(Type entity)
        {
            Assert.That(PublicChangeableCollections(entity), Is.Empty, $"{entity.Name} must not give out a collection its caller can change: clearing it would leave a value the constructor check refused. Declare the property as a read-only list.");
        }

        [Test]
        public void TheClosedCheck_NamesTheTypeAndTheMemberOfAMadeUpTypeThatHandsOutAChangeableCollection()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(PublicChangeableCollections(typeof(OpenMadeUpPeriod)), Is.EqualTo(OpenCollections));
                Assert.That(PublicChangeableCollections(typeof(ClosedMadeUpPeriod)), Is.Empty);
            }
        }

        [Test]
        public void TheClosedCheck_NamesTheTypeAndTheMemberOfAMadeUpTypeThatStaysOpen()
        {
            var openSetters = PublicSettersOtherThanId(typeof(OpenMadeUpPeriod));
            var openConstructors = PublicConstructorsOtherThan(typeof(OpenMadeUpPeriod), PeriodConstructor);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(openSetters, Is.EqualTo(OpenSetters));
                Assert.That(openConstructors, Is.EqualTo(OpenConstructors));
            }
        }

        [Test]
        public void TheClosedCheck_FindsNothingToReportOnAMadeUpTypeThatIsClosed()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(PublicSettersOtherThanId(typeof(ClosedMadeUpPeriod)), Is.Empty);
                Assert.That(PublicConstructorsOtherThan(typeof(ClosedMadeUpPeriod), PeriodConstructor), Is.Empty);
            }
        }

        [Test]
        public void AStoredPeriodThatStartsAfterItsEnd_StillLoadsWithTheStartAndEndAsStored()
        {
            GivenARowIsStored("INSERT INTO \"BlackoutPeriods\" (\"Id\", \"Start\", \"End\", \"Description\") VALUES (11, '2026-04-15', '2026-04-10', 'Stored before the check existed')");

            var loaded = LoadedPeriod(11);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(loaded.Start, Is.EqualTo(new DateOnly(2026, 4, 15)), "A stored row is loaded as it was written: the load path neither refuses nor repairs it.");
                Assert.That(loaded.End, Is.EqualTo(new DateOnly(2026, 4, 10)));
                Assert.That(loaded.Description, Is.EqualTo("Stored before the check existed"));
            }
        }

        [Test]
        public void AStoredRuleWithNoWeekdayAnIntervalOfZeroAndAnEndBeforeItsStart_StillLoadsWithEveryValueAsStored()
        {
            GivenARowIsStored("INSERT INTO \"RecurringBlackoutRules\" (\"Id\", \"Weekdays\", \"IntervalWeeks\", \"Start\", \"End\", \"Description\") VALUES (12, '[]', 0, '2026-04-10', '2026-04-05', 'Stored before the check existed')");

            var loaded = LoadedRule(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(loaded.Weekdays, Is.Empty, "A stored row is loaded as it was written: the load path neither refuses nor repairs it.");
                Assert.That(loaded.IntervalWeeks, Is.Zero);
                Assert.That(loaded.Start, Is.EqualTo(new DateOnly(2026, 4, 10)));
                Assert.That(loaded.End, Is.EqualTo(new DateOnly(2026, 4, 5)));
                Assert.That(loaded.Description, Is.EqualTo("Stored before the check existed"));
            }
        }

        private static List<string> PublicSettersOtherThanId(Type entity)
            => [.. entity.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.Name != nameof(IEntity.Id) && property.SetMethod is { IsPublic: true })
                .Select(property => $"{entity.Name}.{property.Name}")];

        private static List<string> PublicChangeableCollections(Type entity)
            => [.. entity.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.GetMethod is { IsPublic: true } && IsChangeableCollection(property.PropertyType))
                .Select(property => $"{entity.Name}.{property.Name}")];

        private static bool IsChangeableCollection(Type type)
            => type != typeof(string) && type.GetInterfaces().Append(type).Any(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(ICollection<>));

        private static List<string> PublicConstructorsOtherThan(Type entity, Type[] allowed)
            => [.. entity.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .Where(constructor => !constructor.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(allowed))
                .Select(constructor => $"{entity.Name}({string.Join(", ", constructor.GetParameters().Select(parameter => parameter.ParameterType.Name))})")];

        private static string SetterRefusalAdvice(Type entity)
            => $"{entity.Name} must not let any caller set a value past its constructor check. Make these setters private: EF fills them from the stored row by itself.";

        private static string ConstructorRefusalAdvice(Type entity)
            => $"{entity.Name} must offer only its checking constructor. Make the parameterless constructor private: EF still reaches it, no caller can build an unchecked value.";

        private void GivenARowIsStored(string insert)
        {
            using var connection = new SqliteConnection($"Data Source={harness.DatabasePath};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = insert;

            Assert.That(command.ExecuteNonQuery(), Is.EqualTo(1), "The scenario could not store its row.");
        }

        private BlackoutPeriod LoadedPeriod(int id)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            return context.BlackoutPeriods.Single(period => period.Id == id);
        }

        private RecurringBlackoutRule LoadedRule(int id)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            return context.RecurringBlackoutRules.Single(rule => rule.Id == id);
        }

        private sealed class OpenMadeUpPeriod
        {
            public int Id { get; set; }

            public DateOnly Start { get; set; }

            public DateOnly End { get; private set; }

            public string Description { get; init; } = string.Empty;

            public List<string> Tags { get; } = [];
        }

        private sealed class ClosedMadeUpPeriod
        {
            public ClosedMadeUpPeriod(DateOnly start, DateOnly end, string description)
            {
                Start = start;
                End = end;
                Description = description;
            }

            private ClosedMadeUpPeriod()
            {
            }

            public int Id { get; set; }

            public DateOnly Start { get; private set; }

            public DateOnly End { get; private set; }

            public string Description { get; private set; } = string.Empty;

            public IReadOnlyList<string> Tags { get; } = [];
        }
    }
}
