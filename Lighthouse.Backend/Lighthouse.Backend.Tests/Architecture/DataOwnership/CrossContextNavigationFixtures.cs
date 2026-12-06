using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// The rule that no entity navigates into an entity another context owns, applied to any database model and any table catalogue so
    /// the real model and the made-up model meet the same code. An offender is named "Type.Navigation". Two passes find them: every
    /// navigation and skip navigation of the model, private and field-backed ones included because the model holds them, and
    /// every property of an entity type, private ones included, that the model does not map but that returns another context's entity or a collection of
    /// it. The ceiling: a navigation that the model does not know and that is not public is not seen (a field that the model does not map is not a property and is not read), and the far end of a many-to-many declared on one side only has no member in code and is not named on its own.
    /// </summary>
    internal static class NavigationIntoAnotherContextRule
    {
        public static IReadOnlyList<string> Offenders(IModel model, IReadOnlyDictionary<string, string> ownerByEntity)
        {
            var entityTypes = model.GetEntityTypes().ToList();

            var mapped = entityTypes.SelectMany(entity => MappedNavigationsOf(entity).Select(navigation => (Entity: entity, navigation.Name, Target: navigation.TargetEntityType)))
                .Where(navigation => OwnersDiffer(navigation.Entity, navigation.Target, ownerByEntity))
                .Select(navigation => $"{NameOf(navigation.Entity)}.{navigation.Name}");

            var unmapped = entityTypes.Where(entity => !entity.HasSharedClrType)
                .SelectMany(entity => UnmappedNavigationShapedPropertiesOf(entity, ownerByEntity));

            return [.. mapped.Concat(unmapped).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        }

        private static IEnumerable<(string Name, IEntityType TargetEntityType)> MappedNavigationsOf(IEntityType entity)
            => entity.GetDeclaredNavigations().Where(HasAMemberInCode).Select(navigation => (navigation.Name, navigation.TargetEntityType))
                .Concat(entity.GetDeclaredSkipNavigations().Where(HasAMemberInCode).Select(navigation => (navigation.Name, navigation.TargetEntityType)));

        // The far end of a many-to-many that is declared on one side only exists in the model alone: no code reaches it, and it goes when the declared side goes.
        private static bool HasAMemberInCode(IReadOnlyNavigationBase navigation) => navigation.PropertyInfo is not null || navigation.FieldInfo is not null;

        private static IEnumerable<string> UnmappedNavigationShapedPropertiesOf(IEntityType entity, IReadOnlyDictionary<string, string> ownerByEntity)
        {
            if (!ownerByEntity.TryGetValue(KeyOf(entity), out var owner))
            {
                return [];
            }

            return entity.ClrType
                .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(property => entity.FindProperty(property.Name) is null && entity.FindNavigation(property.Name) is null && entity.FindSkipNavigation(property.Name) is null)
                .Where(property => ElementTypeOf(property.PropertyType) is { FullName: { } target } && ownerByEntity.TryGetValue(target, out var targetOwner) && targetOwner != owner)
                .Select(property => $"{NameOf(entity)}.{property.Name}");
        }

        private static Type? ElementTypeOf(Type type)
        {
            if (type.IsArray)
            {
                return type.GetElementType();
            }

            var enumerable = new[] { type }.Concat(type.GetInterfaces()).FirstOrDefault(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>));
            return enumerable is null ? type : enumerable.GetGenericArguments()[0];
        }

        private static bool OwnersDiffer(IEntityType declaring, IEntityType target, IReadOnlyDictionary<string, string> ownerByEntity)
            => ownerByEntity.TryGetValue(KeyOf(declaring), out var declaringOwner)
                && ownerByEntity.TryGetValue(KeyOf(target), out var targetOwner)
                && declaringOwner != targetOwner;

        private static string KeyOf(IEntityType entity) => entity.HasSharedClrType ? entity.Name : entity.ClrType.FullName ?? entity.Name;

        private static string NameOf(IEntityType entity) => entity.HasSharedClrType ? entity.Name : entity.ClrType.Name;
    }

    /// <summary>
    /// What the rule reads from the real thing: the database model, built from the mapping code with no connection, and the baseline,
    /// found by its full type name so that its absence is a failed check and not a build error. The baseline type offers one static
    /// list Offenders of "Type.Navigation" lines.
    /// </summary>
    internal static class TheRealDatabaseModelAndItsBaseline
    {
        private static string BaselineTypeName => string.Join(".", "Lighthouse", "Backend", "Tests", "Architecture", "DataOwnership", "NavigationsIntoAnotherContext");

        public static IModel Model()
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite("Data Source=not-opened.db").Options;
            using var context = new LighthouseAppContext(options, Mock.Of<ICryptoService>(), NullLogger<LighthouseAppContext>.Instance);
            return context.GetService<IDesignTimeModel>().Model;
        }

        public static IReadOnlyList<string> Baseline()
        {
            var baseline = typeof(TheRealDatabaseModelAndItsBaseline).Assembly.GetType(BaselineTypeName);
            if (baseline is null)
            {
                return [];
            }

            var list = baseline.GetProperty("Offenders", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as IEnumerable<string>
                ?? throw new InvalidOperationException($"{BaselineTypeName} has no static list Offenders of text lines. Give it a list Offenders of 'Type.Navigation' lines.");

            return [.. list];
        }
    }

    /// <summary>The comparison of the baseline with the code, with the rule's fix hint.</summary>
    internal static class TheNavigationBaselineComparison
    {
        public static void AssertListMatches(IEnumerable<string> offenders, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                offenders,
                listed,
                "An entity navigates into an entity another context owns: refer to it by id instead, or, if it must stay for now, add the line to NavigationsIntoAnotherContext. Hiding the navigation (private, or backed by a field) does not take it out of the rule, because the database model still holds it.");
    }

    /// <summary>The made-up database model with one planted navigation per way of navigating, and who owns each made-up entity.</summary>
    internal static class TheMadeUpDatabaseModel
    {
        private static readonly Lazy<IModel> TheModel = new(() =>
        {
            var options = new DbContextOptionsBuilder<TheMadeUpWarehouseContext>().UseSqlite("Data Source=not-opened.db").Options;
            using var context = new TheMadeUpWarehouseContext(options);
            return context.GetService<IDesignTimeModel>().Model;
        });

        public static IModel Model => TheModel.Value;

        public static IReadOnlyDictionary<string, string> OwnerByEntity { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [typeof(Lighthouse.Backend.Modules.DataOwnershipFixtures.Warehouse.Crate).FullName!] = "Warehouse",
            [typeof(Lighthouse.Backend.Modules.DataOwnershipFixtures.Warehouse.Label).FullName!] = "Warehouse",
            [typeof(Lighthouse.Backend.Modules.DataOwnershipFixtures.Dock.Pallet).FullName!] = "Dock",
            [typeof(Lighthouse.Backend.Modules.DataOwnershipFixtures.Dock.Forklift).FullName!] = "Dock",
        };

        public static IReadOnlyList<string> Offenders() => NavigationIntoAnotherContextRule.Offenders(Model, OwnerByEntity);
    }

    internal sealed class TheMadeUpWarehouseContext(DbContextOptions<TheMadeUpWarehouseContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Lighthouse.Backend.Modules.DataOwnershipFixtures.Warehouse.Label>();
            modelBuilder.Entity<Lighthouse.Backend.Modules.DataOwnershipFixtures.Warehouse.Crate>(crate =>
            {
                crate.HasOne(c => c.Pallet).WithMany().HasForeignKey(c => c.PalletId);
                crate.HasOne(c => c.Label).WithMany().HasForeignKey(c => c.LabelId);
                crate.HasMany(c => c.Forklifts).WithMany(f => f.Crates);
            });
            modelBuilder.Entity<Lighthouse.Backend.Modules.DataOwnershipFixtures.Dock.Pallet>()
                .HasOne(typeof(Lighthouse.Backend.Modules.DataOwnershipFixtures.Warehouse.Crate), "HiddenCrate")
                .WithMany()
                .HasForeignKey("CrateId");
        }
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures.Warehouse
{
    public sealed class Crate
    {
        public int Id { get; set; }

        public int? PalletId { get; set; }

        // Planted: a public navigation into the other context's entity.
        public Dock.Pallet? Pallet { get; set; }

        public int? LabelId { get; set; }

        // Within one context: never named.
        public Label? Label { get; set; }

        // Planted: a collection navigation into the other context's entity, a many-to-many skip navigation.
        public List<Dock.Forklift> Forklifts { get; } = [];

        // Planted: the model does not map it, and it still hands out the other context's entities.
        [NotMapped]
        public IEnumerable<Dock.Pallet> PalletsOnTheSide => Pallet is null ? [] : [Pallet];

        // Planted: the same, kept private.
        private IEnumerable<Dock.Pallet> PalletsKeptQuietly => Pallet is null ? [] : [Pallet];

        public int HowManyPalletsAreKeptQuietly => PalletsKeptQuietly.Count();

        // Within one context, unmapped: never named.
        [NotMapped]
        public IEnumerable<Label> Labels => Label is null ? [] : [Label];
    }

    public sealed class Label
    {
        public int Id { get; set; }
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures.Dock
{
    public sealed class Pallet
    {
        public int Id { get; set; }

        public int? CrateId { get; set; }

        // Planted: a private navigation, mapped by name. Hiding it does not take it out of the model.
        private Warehouse.Crate? HiddenCrate { get; set; }

        public bool HoldsACrate => HiddenCrate is not null;
    }

    public sealed class Forklift
    {
        public int Id { get; set; }

        public List<Warehouse.Crate> Crates { get; } = [];
    }
}
