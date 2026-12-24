using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>Which of the three lists a writer of another context's table belongs on.</summary>
    public enum WriterKind
    {
        CrossContext,
        PlatformByDesign,
        NotYetInAModule,
    }

    /// <summary>One type writing one table it does not own, and the list it belongs on.</summary>
    internal sealed record TableWrite(string Writer, string Table, WriterKind Kind)
    {
        public string Label => $"{Writer} -> {Table}";
    }

    /// <summary>
    /// Which context a writer belongs to: the pattern a context's namespace matches (its first group named "context" is the context),
    /// the pattern the Platform lane's namespaces match, and, for a type that still sits in the Models, its owner by full type name.
    /// A type nested in another belongs where its outermost type does. A writer that none of the three places is not yet in a module.
    /// </summary>
    internal sealed record WriterRoots(Regex ContextNamespace, Regex PlatformNamespace, IReadOnlyDictionary<string, string> OwnerByModelsType)
    {
        // Built from parts: a whole-string pattern naming the modules root would be read as a rule pattern by the move checks.
        private static string Root => string.Join(@"\.", "Lighthouse", "Backend");

        public static WriterRoots OfTheProduct { get; } = new(
            new Regex($@"^{Root}\.Modules\.(?<context>[^.]+)(\.|$)", RegexOptions.None, TimeSpan.FromSeconds(1)),
            new Regex($@"^{Root}\.Platform(\.|$)", RegexOptions.None, TimeSpan.FromSeconds(1)),
            TheOwnersOfModelsTypes.In(KernelCatalogue.Rows));

        public static Regex OnlyTheMadeUpContexts { get; } = new($@"^{Root}\.(Modules|Models)\.DataOwnershipFixtures(\.|$)", RegexOptions.None, TimeSpan.FromSeconds(1));

        public static WriterRoots OfTheMadeUpContexts { get; } = new(
            new Regex($@"^{Root}\.Modules\.DataOwnershipFixtures\.(?<context>[^.]+)(\.|$)", RegexOptions.None, TimeSpan.FromSeconds(1)),
            new Regex($@"^{Root}\.Modules\.DataOwnershipFixtures\.PlatformLane(\.|$)", RegexOptions.None, TimeSpan.FromSeconds(1)),
            TheOwnersOfModelsTypes.In([]));
    }

    /// <summary>
    /// The owner-only write rule, applied to any compiled code and any table catalogue so the real code and the made-up code meet the
    /// same rule. A write is a call, read from the compiled code of every type including lambdas and async methods (counted against
    /// the type that wrote them), to: an add, update, remove or attach on a DbSet or on the database context; an ExecuteUpdate or
    /// ExecuteDelete over a table; an add, update or remove on a repository; or a property setter of a table's entity.
    /// A repository deriving the generic repository base of a table is that table's owner's adapter. An aggregate that still sits in
    /// the Models counts as part of the context the kernel catalogue gives it, and one without an owner there as not yet in a module.
    /// The database context itself is exempt, because it prepares what is saved.
    /// </summary>
    internal static class OwnerOnlyWriteRule
    {
        private const string TheDatabaseContext = "Lighthouse.Backend.Data.LighthouseAppContext";

        private const string TheRepositoryBase = "Lighthouse.Backend.Services.Implementation.Repositories.RepositoryBase`1";

        private const string ThePlatformLane = "Platform";

        private static readonly string[] SetWrites = ["Add", "Update", "Remove", "Attach"];

        private static readonly string[] QueryExtensions = ["Microsoft.EntityFrameworkCore.RelationalQueryableExtensions", "Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions"];

        private static readonly string[] QueryWrites = ["ExecuteUpdate", "ExecuteDelete"];

        private static readonly string[] GenericOwnersOfWrites =
        [
            "Microsoft.EntityFrameworkCore.DbSet`1",
            "Lighthouse.Backend.Services.Interfaces.Repositories.IRepository`1",
            TheRepositoryBase,
        ];

        public static IReadOnlyList<TableWrite> WritesOfAnotherContextsTables(ModuleDefinition module, IReadOnlyDictionary<string, string> ownerByEntity, WriterRoots roots, Regex? onlyNamespace = null)
        {
            var allTypes = module.Types.Where(type => onlyNamespace is null || onlyNamespace.IsMatch(type.Namespace)).SelectMany(TypeAndNested).ToList();
            var byName = allTypes.ToDictionary(type => NameOf(type), StringComparer.Ordinal);

            return [.. allTypes
                .Where(type => NameOf(type) != TheDatabaseContext && !NameOf(type).StartsWith(TheDatabaseContext + "+", StringComparison.Ordinal))
                .SelectMany(type => WritesIn(type, ownerByEntity, byName).Select(table => (Writer: IlDependencies.DeclaringTypeOf(NameOf(type)), Table: table)))
                .Distinct()
                .Select(write => Judge(write.Writer, write.Table, byName, ownerByEntity, roots))
                .OfType<TableWrite>()
                .OrderBy(write => write.Label, StringComparer.Ordinal)];
        }

        private static TableWrite? Judge(string writer, string tableEntity, Dictionary<string, TypeDefinition> byName, IReadOnlyDictionary<string, string> ownerByEntity, WriterRoots roots)
        {
            var writerType = byName[writer];
            var writerContext = AdaptedTableOf(writerType, byName) is { } adapted && ownerByEntity.TryGetValue(adapted, out var adaptedOwner)
                ? adaptedOwner
                : null;

            var owner = ownerByEntity[tableEntity];
            var table = tableEntity[(tableEntity.LastIndexOfAny(['.', '+']) + 1)..];

            if (writerContext is not null)
            {
                return writerContext == owner ? null : new TableWrite(writer, table, WriterKind.CrossContext);
            }

            var context = ContextOf(writerType, roots);
            if (context == owner)
            {
                return null;
            }

            return new TableWrite(writer, table, context switch
            {
                null => WriterKind.NotYetInAModule,
                ThePlatformLane => WriterKind.PlatformByDesign,
                _ => WriterKind.CrossContext,
            });
        }

        private static string? ContextOf(TypeDefinition writer, WriterRoots roots)
        {
            var home = IlDependencies.NamespaceOf(writer);
            if (roots.PlatformNamespace.IsMatch(home))
            {
                return ThePlatformLane;
            }

            var context = roots.ContextNamespace.Match(home);
            var outermostType = NameOf(writer).Split('+')[0];

            return context.Success ? context.Groups["context"].Value : roots.OwnerByModelsType.GetValueOrDefault(outermostType);
        }

        private static string? AdaptedTableOf(TypeDefinition type, Dictionary<string, TypeDefinition> byName)
        {
            var current = type.BaseType;
            while (current is not null)
            {
                if (current is GenericInstanceType generic && generic.ElementType.FullName == TheRepositoryBase)
                {
                    return NameOf(generic.GenericArguments[0]);
                }

                current = byName.TryGetValue(NameOf(current), out var known) ? known.BaseType : null;
            }

            return null;
        }

        private static IEnumerable<string> WritesIn(TypeDefinition type, IReadOnlyDictionary<string, string> ownerByEntity, Dictionary<string, TypeDefinition> byName)
            => type.Methods
                .Where(method => method.HasBody)
                .SelectMany(method => WritesInMethod(method, ownerByEntity, byName));

        // A setter in a method that creates a row of that table fills in a new row, not a stored one. IL cannot tell the new object from another receiver of the same table, so this is a ceiling.
        private static IEnumerable<string> WritesInMethod(MethodDefinition method, IReadOnlyDictionary<string, string> ownerByEntity, Dictionary<string, TypeDefinition> byName)
        {
            var instructions = method.Body.Instructions;
            var created = instructions.Where(instruction => instruction.OpCode.Code == Code.Newobj).Select(instruction => ((MethodReference)instruction.Operand).DeclaringType).ToList();

            var writer = byName[IlDependencies.DeclaringTypeOf(NameOf(method.DeclaringType))];

            return instructions
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .Where(called => !(called.Name.StartsWith("set_", StringComparison.Ordinal) && IsOrDerivesFrom(writer, NameOf(called.DeclaringType), byName)))
                .SelectMany(called => TablesWrittenBy(called, ownerByEntity, byName).Select(table => (Called: called, Table: table)))
                .Where(write => ownerByEntity.ContainsKey(write.Table))
                .Where(write => !write.Called.Name.StartsWith("set_", StringComparison.Ordinal) || !created.Any(type => type.FullName.Replace('/', '+') is var name && (name == write.Table || (byName.TryGetValue(name, out var known) && IsOrDerivesFrom(known, write.Table, byName)))))
                .Select(write => write.Table);
        }

        private static bool IsOrDerivesFrom(TypeDefinition type, string entity, Dictionary<string, TypeDefinition> byName)
        {
            var current = (TypeReference?)type;
            while (current is not null)
            {
                if (NameOf(current) == entity)
                {
                    return true;
                }

                current = byName.TryGetValue(NameOf(current), out var known) ? known.BaseType : null;
            }

            return false;
        }

        private static IEnumerable<string> TablesWrittenBy(MethodReference called, IReadOnlyDictionary<string, string> ownerByEntity, Dictionary<string, TypeDefinition> byName)
        {
            if (called.DeclaringType is GenericInstanceType set && GenericOwnersOfWrites.Contains(set.ElementType.FullName) && SetWrites.Any(write => called.Name.StartsWith(write, StringComparison.Ordinal)))
            {
                return [NameOf(set.GenericArguments[0])];
            }

            if (called is GenericInstanceMethod generic && generic.GenericArguments.Count > 0)
            {
                var isContextWrite = called.DeclaringType.FullName == "Microsoft.EntityFrameworkCore.DbContext" && SetWrites.Any(write => called.Name.StartsWith(write, StringComparison.Ordinal));
                var isQueryWrite = QueryExtensions.Contains(called.DeclaringType.FullName) && QueryWrites.Any(write => called.Name.StartsWith(write, StringComparison.Ordinal));

                if (isContextWrite || isQueryWrite)
                {
                    return [NameOf(generic.GenericArguments[0])];
                }
            }

            if (called.DeclaringType.Name.EndsWith("Repository", StringComparison.Ordinal) && SetWrites.Any(write => called.Name.StartsWith(write, StringComparison.Ordinal)))
            {
                return called.Parameters.Select(parameter => NameOf(parameter.ParameterType)).Where(ownerByEntity.ContainsKey);
            }

            if (called.Name.StartsWith("set_", StringComparison.Ordinal))
            {
                var declaring = NameOf(called.DeclaringType);

                // A setter declared on a base class that several tables share writes each of those tables.
                return ownerByEntity.ContainsKey(declaring)
                    ? [declaring]
                    : byName.ContainsKey(declaring) ? ownerByEntity.Keys.Where(entity => byName.TryGetValue(entity, out var known) && IsOrDerivesFrom(known, declaring, byName)) : [];
            }

            return [];
        }

        private static IEnumerable<TypeDefinition> TypeAndNested(TypeDefinition type) => [type, .. type.NestedTypes.SelectMany(TypeAndNested)];

        private static string NameOf(TypeReference type) => type.FullName.Replace('/', '+');
    }

    /// <summary>
    /// The three lists the rule compares the code with, found by the full name of the type that holds them so that its absence is
    /// a failed check and not a build error. The type offers three static lists of "Writer -> Table" lines: CrossContextWriters,
    /// PlatformWritesByDesign and WritersNotYetInAModule. Each line is the writer's full type name, an arrow, and the entity's short name.
    /// </summary>
    internal static class TheListedWriters
    {
        private const string ListsTypeName = "Lighthouse.Backend.Tests.Architecture.DataOwnership.WritesIntoAnotherContextsTable";

        public static IReadOnlyList<string> For(WriterKind kind)
        {
            var lists = typeof(TheListedWriters).Assembly.GetType(ListsTypeName);
            if (lists is null)
            {
                return [];
            }

            var propertyName = kind switch
            {
                WriterKind.CrossContext => "CrossContextWriters",
                WriterKind.PlatformByDesign => "PlatformWritesByDesign",
                _ => "WritersNotYetInAModule",
            };

            var list = lists.GetProperty(propertyName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) as IEnumerable<string>
                ?? throw new InvalidOperationException($"{ListsTypeName} has no static list {propertyName} of text lines. Give it the three lists CrossContextWriters, PlatformWritesByDesign and WritersNotYetInAModule.");

            return [.. list];
        }
    }

    /// <summary>The comparison of one list with the code, with the rule's fix hint, which says what the rule cannot see.</summary>
    internal static class TheListComparison
    {
        public const string Ceiling = "Raw SQL text is not parsed, and a method on another context's entity (one that changes its own fields) is not seen as a write; a setter in a method that also creates a row of that table is taken as filling the new row, even when it is called on another object; a setter that a type, or a type derived from it, calls on its own fields is the entity changing itself and not a write (a setter called on another object of the same type is not told apart). Only the calls named in the rule are.";

        public static void AssertListMatches(IEnumerable<TableWrite> writes, WriterKind kind, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                writes.Where(write => write.Kind == kind).Select(write => write.Label),
                listed,
                $"A context writes a table it does not own: let the owner write it (a domain event or the owner's port), or, if it must stay for now, add the line to the {kind} list. {Ceiling}");
    }

    /// <summary>The catalogue read the way the rule reads it: entity full name to owning context.</summary>
    internal static class TheOwnersOfTheRealTables
    {
        public static IReadOnlyDictionary<string, string> ByEntity()
            => TheDatabaseAndItsCatalogue.Catalogue()
                .GroupBy(entry => entry.Key, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First().Owner, StringComparer.Ordinal);
    }

    /// <summary>Who owns each type that still sits in the Models, by full type name. A type of the shared kernel has no owner and is left out.</summary>
    internal static class TheOwnersOfModelsTypes
    {
        public static IReadOnlyDictionary<string, string> In(IReadOnlyList<CatalogueRow> catalogue)
            => catalogue
                .Where(row => row.Standing == KernelStanding.Owned)
                .ToDictionary(row => $"{KernelCatalogue.TheModelsRoot}.{row.Type}", row => row.Owner, StringComparer.Ordinal);
    }

    /// <summary>The made-up tables the planted writers write, and who owns them.</summary>
    internal static class TheMadeUpOwners
    {
        public static IReadOnlyDictionary<string, string> ByEntity { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [typeof(Lighthouse.Backend.Modules.DataOwnershipFixtures.Beta.Gadget).FullName!] = "Beta",
            [typeof(Lighthouse.Backend.Modules.DataOwnershipFixtures.Alpha.Cog).FullName!] = "Alpha",
        };
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures.Beta
{
    public sealed class Gadget : Alpha.GadgetBase, IEntity
    {
        public int Id { get; set; }
    }

    // Writes the table it owns: never named.
    internal sealed class GadgetKeeper(DbSet<Gadget> gadgets)
    {
        public void Shelve() => gadgets.Add(new Gadget());

        public void Rename(Gadget gadget) => gadget.Name = "kept";
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures.Alpha
{
// A base shared by another context's entity: copying its own fields in its constructor writes nothing stored.
    public abstract class GadgetBase
    {
        protected GadgetBase()
        {
        }

        protected GadgetBase(GadgetBase other) => CopyFrom(other);

        public void CopyFrom(GadgetBase other) => Name = other.Name;

        public string Name { get; set; } = string.Empty;
    }

    public sealed class Cog
    {
        public int Id { get; set; }
    }

    internal sealed class CogKeeper(DbSet<Cog> cogs)
    {
        public void Shelve() => cogs.Add(new Cog());
    }

    internal sealed class ReadsGadgets(DbSet<Beta.Gadget> gadgets)
    {
        public int HowMany() => gadgets.Count();
    }

    internal sealed class AddsGadgetsThroughTheSet(DbSet<Beta.Gadget> gadgets)
    {
        public void Add() => gadgets.Add(new Beta.Gadget());
    }

    internal sealed class ClearsGadgetsWithOneStatement(DbSet<Beta.Gadget> gadgets)
    {
        public Task<int> Clear() => gadgets.ExecuteDeleteAsync();
    }

    internal sealed class UpdatesGadgetsThroughTheSet(DbSet<Beta.Gadget> gadgets)
    {
        public void Update(Beta.Gadget gadget) => gadgets.Update(gadget);
    }

    internal sealed class AttachesGadgetsThroughTheSet(DbSet<Beta.Gadget> gadgets)
    {
        public void Attach(Beta.Gadget gadget) => gadgets.Attach(gadget);
    }

    internal sealed class RenamesGadgetsWithOneStatement(DbSet<Beta.Gadget> gadgets)
    {
        public Task<int> Rename() => gadgets.ExecuteUpdateAsync(setters => setters.SetProperty(gadget => gadget.Name, "renamed"));
    }

    // Fills in a row it has just made: nothing stored is written.
    internal sealed class FillsInANewGadget
    {
        public Beta.Gadget Make() => new() { Name = "new" };
    }

    internal sealed class RenamesAGadget
    {
        public void Rename(Beta.Gadget gadget) => gadget.Name = "renamed";
    }

    internal sealed class RemovesGadgetsInsideALambda(DbSet<Beta.Gadget> gadgets)
    {
        public Action Later(Beta.Gadget gadget) => () => gadgets.Remove(gadget);
    }

    internal interface IGadgetRepository
    {
        void Add(Beta.Gadget item);
    }

    internal sealed class AddsGadgetsThroughANamedRepository(IGadgetRepository gadgets)
    {
        public void Add() => gadgets.Add(new Beta.Gadget());
    }

    internal sealed class AddsGadgetsThroughTheRepositoryPort(IRepository<Beta.Gadget> gadgets)
    {
        public void Add() => gadgets.Add(new Beta.Gadget());
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures.PlatformLane
{
    internal sealed class SweepsGadgets(DbSet<Beta.Gadget> gadgets)
    {
        public void Sweep(Beta.Gadget gadget) => gadgets.Remove(gadget);
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures
{
    // A type that lives in no module, as an API controller does today.
    internal sealed class RemovesGadgetsFromOutsideEveryModule(DbSet<Beta.Gadget> gadgets)
    {
        public void Remove(Beta.Gadget gadget) => gadgets.Remove(gadget);
    }

    // The repository of Gadget: writing Gadget is its own table, writing Cog is another context's.
    internal sealed class GadgetRepository(Lighthouse.Backend.Data.LighthouseAppContext context, Microsoft.Extensions.Logging.ILogger<RepositoryBase<Beta.Gadget>> logger)
        : RepositoryBase<Beta.Gadget>(context, appContext => appContext.Set<Beta.Gadget>(), logger)
    {
        public void ShelveAGadget() => Context.Set<Beta.Gadget>().Add(new Beta.Gadget());

        public void ShelveACog() => Context.Set<Alpha.Cog>().Add(new Alpha.Cog());
    }
}
