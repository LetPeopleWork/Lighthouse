using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A Feature's work belongs to Work Items and the Team it is assigned to belongs to the Organisation, so the work row
    /// holds only the Team's level and id. Loading a Feature must not be able to load a Team through it. The row still points at its
    /// Team in the database exactly as today: the same column, constraint, required-ness, cascade and unique index, on
    /// both database providers. The models read here are the ones EF builds from the mapping code; nothing is connected to.
    /// </summary>
    [TestFixture]
    public class FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest
    {
        private static readonly string[] TheTeamLevelAndId = ["TeamLevelId", "TeamId"];
        private static readonly string[] TheUnitKey = ["LevelId", "Id"];
        private static readonly string[] OneRowPerFeatureAndTeam = ["FeatureId", "TeamId"];

        private const string WorkTable = "FeatureWork";
        private const string TodaysConstraint = "FK_FeatureWork_Units_TeamLevelId_TeamId";
        private const string TodaysUniqueIndex = "IX_FeatureWork_FeatureId_TeamId";

        private static readonly string[] Providers = ["SQLite", "PostgreSQL"];

        private readonly Dictionary<string, IModel> modelByProvider = [];

        [OneTimeSetUp]
        public void BuildTheMappedModelOfEachProvider()
        {
            modelByProvider["SQLite"] = MappedModel(new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite("Data Source=not-opened.db").Options);
            modelByProvider["PostgreSQL"] = MappedModel(new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseNpgsql("Host=not-opened;Database=not-opened").Options);
        }

        [TestCaseSource(nameof(Providers))]
        public void FeatureWorkHoldsOnlyTheTeamIdAndNoWayToLoadTheTeam(string provider)
        {
            var work = FeatureWorkIn(provider);

            var teamMembersStillThere = NavigationsBetweenTheWorkAndTheTeam(provider, work)
                .Concat(MembersReachingATeam(typeof(FeatureWork)))
                .Concat(MembersReachingATeam(typeof(Feature)))
                .Distinct();

            Assert.That(teamMembersStillThere, Is.Empty,
                $"On {provider} a Feature's work still reaches the Team it is assigned to through the members named here. "
                + "Loading a Feature then loads the Team on the other side of the Work Items and Organisation boundary. "
                + "Remove the members, keep only TeamId on the work, and read Team names through the unit reader.");
        }

        [TestCaseSource(nameof(Providers))]
        public void FeatureWorkStillPointsAtItsTeamByTodaysForeignKey(string provider)
        {
            var toTeam = ForeignKeyToTheTeam(FeatureWorkIn(provider));

            Assert.That(toTeam, Is.Not.Null,
                $"On {provider} a Feature's work has no foreign key to its Team. Without it the database keeps work rows for a deleted Team. "
                + "Map (TeamLevelId, TeamId) as the foreign key to Team.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(toTeam!.Properties.Select(p => p.GetColumnName()), Is.EqualTo(TheTeamLevelAndId),
                    $"On {provider} the work refers to its Team by columns other than (TeamLevelId, TeamId). A Team is a unit on the Team level, so its key is its level and its number. Keep (TeamLevelId, TeamId) as the foreign key.");
                Assert.That(toTeam.PrincipalKey.Properties.Select(p => p.Name), Is.EqualTo(TheUnitKey),
                    $"On {provider} the work's foreign key points at Team columns other than its level and number. Point it at the unit key (LevelId, Id).");
                Assert.That(toTeam.IsRequired, Is.True,
                    $"On {provider} a Feature's work may exist without a Team. Today every work row belongs to one. Keep the foreign key required.");
                Assert.That(toTeam.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade),
                    $"On {provider} deleting a Team no longer deletes the work rows assigned to it. Keep the cascade on the (TeamLevelId, TeamId) foreign key.");
                Assert.That(toTeam.GetConstraintName(), Is.EqualTo(TodaysConstraint),
                    $"On {provider} the foreign key from the work to its Team is named {toTeam.GetConstraintName()}. A renamed constraint is a schema change. Keep {TodaysConstraint}.");
            }
        }

        [TestCaseSource(nameof(Providers))]
        public void AFeatureHoldsAtMostOneWorkRowPerTeam(string provider)
        {
            var work = FeatureWorkIn(provider);

            var unique = work.GetIndexes().SingleOrDefault(i => i.IsUnique
                && i.Properties.OfType<IProperty>().Select(p => p.GetColumnName()).SequenceEqual(OneRowPerFeatureAndTeam));

            Assert.That(unique, Is.Not.Null,
                $"On {provider} a Feature's work has no unique index on (FeatureId, TeamId), so one Feature could hold two work rows for the same Team. "
                + "Keep the unique index on FeatureId and TeamId.");
            Assert.That(unique.GetDatabaseName(), Is.EqualTo(TodaysUniqueIndex),
                $"On {provider} the unique index of the work is named {unique.GetDatabaseName()}. A renamed index is a schema change. Keep {TodaysUniqueIndex}.");
        }

        private static IModel MappedModel(DbContextOptions<LighthouseAppContext> options)
        {
            using var context = new LighthouseAppContext(options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());
            return context.GetService<IDesignTimeModel>().Model;
        }

        private IEntityType FeatureWorkIn(string provider)
        {
            var work = modelByProvider[provider].FindEntityType(typeof(FeatureWork));
            Assert.That(work, Is.Not.Null,
                $"The {provider} model no longer maps a Feature's work, so its table would be dropped. Keep FeatureWork mapped.");
            Assert.That(work!.GetTableName(), Is.EqualTo(WorkTable),
                $"On {provider} a Feature's work is stored in table {work.GetTableName()}. A different table is a schema change. Keep the table {WorkTable}.");
            return work;
        }

        private static IForeignKey? ForeignKeyToTheTeam(IEntityType work)
            => work.GetForeignKeys().SingleOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(Team));

        private IEnumerable<string> NavigationsBetweenTheWorkAndTheTeam(string provider, IEntityType work)
        {
            var fromTheWork = work.GetNavigations().Where(n => n.TargetEntityType.ClrType == typeof(Team))
                .Select(n => $"FeatureWork.{n.Name}");
            var intoTheWork = modelByProvider[provider].GetEntityTypes()
                .Where(e => e.ClrType == typeof(Team))
                .SelectMany(e => e.GetNavigations().Where(n => n.TargetEntityType == work).Select(n => $"Team.{n.Name}"));
            return fromTheWork.Concat(intoTheWork);
        }

        private static IEnumerable<string> MembersReachingATeam(Type owner)
            => owner.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute)) && ReachesATeam(MemberType(m)))
                .Select(m => $"{owner.Name}.{m.Name}");

        private static bool ReachesATeam(Type? type)
            => type != null
               && (typeof(Team).IsAssignableFrom(type)
                   || (type != typeof(string) && type.GetInterfaces().Append(type)
                       .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                                 && typeof(Team).IsAssignableFrom(i.GetGenericArguments()[0]))));

        private static Type? MemberType(MemberInfo member) => member switch
        {
            PropertyInfo property => property.PropertyType,
            FieldInfo field => field.FieldType,
            _ => null,
        };
    }
}
