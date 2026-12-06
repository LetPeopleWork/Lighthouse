using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>A table of the database model: its catalogue key (the entity type's full name, or the join table's name) and the namespace its entity type lives in.</summary>
    internal sealed record MappedTable(string Key, string Namespace);

    /// <summary>One line of the ownership catalogue: the table's key and the name of the context that owns it.</summary>
    internal sealed record OwnerEntry(string Key, string Owner);

    /// <summary>
    /// What the ownership check reads from the real thing: the tables of the database model, built from the mapping code with no
    /// connection, and the catalogue, found by its full type name so that its absence is a failed check and not a build error.
    /// The catalogue offers its lines as a static Entries list; each line has an Entity (the entity type, or the join table's name
    /// as text), an Owner (the owning context) and an Aggregate.
    /// </summary>
    internal static class TheDatabaseAndItsCatalogue
    {
        private const string CatalogueTypeName = "Lighthouse.Backend.Tests.Architecture.DataOwnership.TableOwnership";

        public static IReadOnlyList<MappedTable> MappedTables()
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite("Data Source=not-opened.db").Options;
            using var context = new LighthouseAppContext(options, Mock.Of<ICryptoService>(), NullLogger<LighthouseAppContext>.Instance);
            var model = context.GetService<IDesignTimeModel>().Model;

            return [.. model.GetEntityTypes().Select(entity => new MappedTable(
                entity.HasSharedClrType ? entity.Name : entity.ClrType.FullName ?? entity.Name,
                entity.ClrType.Namespace ?? string.Empty))];
        }

        public static IReadOnlyList<OwnerEntry> Catalogue()
        {
            var catalogue = typeof(TheDatabaseAndItsCatalogue).Assembly.GetType(CatalogueTypeName);
            var entries = catalogue?.GetProperty("Entries", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as System.Collections.IEnumerable;
            if (entries is null)
            {
                return [];
            }

            return [.. entries.Cast<object>().Select(entry => new OwnerEntry(NameOf(Read(entry, "Entity")), Read(entry, "Owner").ToString()!))];
        }

        private static object Read(object entry, string member)
        {
            var property = entry.GetType().GetProperty(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return property?.GetValue(entry) ?? throw new InvalidOperationException($"A catalogue line has no {member}. Give every TableOwnership line an Entity, an Owner and an Aggregate.");
        }

        private static string NameOf(object entity) => entity is Type type ? type.FullName! : (string)entity;
    }

    /// <summary>The ownership rule itself, applied to any model and any catalogue, so the real ones and the made-up ones meet the same code.</summary>
    internal static class TableOwnershipRule
    {
        // Built from parts: a whole-string pattern naming the modules root would be read as a rule pattern by the move checks.
        private static readonly Regex AModuleDomainNamespace = new(
            $@"^{string.Join(@"\.", "Lighthouse", "Backend", "Modules")}\.(?<context>[^.]+)\.Domain(\.|$)",
            RegexOptions.None,
            TimeSpan.FromSeconds(1));

        public static IReadOnlyList<string> Findings(IEnumerable<MappedTable> mapped, IEnumerable<OwnerEntry> catalogue)
        {
            var tables = mapped.ToList();
            var entries = catalogue.ToList();
            var findings = new List<string>();

            foreach (var table in tables.OrderBy(table => table.Key, StringComparer.Ordinal))
            {
                var owners = entries.Where(entry => entry.Key == table.Key).Select(entry => entry.Owner).ToList();
                if (owners.Count == 0)
                {
                    findings.Add($"{table.Key} is in the database model and has no owner. Add it to TableOwnership with its owning context.");
                    continue;
                }

                if (owners.Count > 1)
                {
                    findings.Add($"{table.Key} is claimed by {owners.Count} entries ({string.Join(", ", owners)}). A table has exactly one owner: keep one entry.");
                }

                var home = AModuleDomainNamespace.Match(table.Namespace);
                if (home.Success && owners.Any(owner => owner != home.Groups["context"].Value))
                {
                    findings.Add($"{table.Key} lives in the {home.Groups["context"].Value} module but is owned by {string.Join(", ", owners.Where(owner => owner != home.Groups["context"].Value))}. Make {home.Groups["context"].Value} its owner, or move the type.");
                }
            }

            var mappedKeys = tables.Select(table => table.Key).ToHashSet(StringComparer.Ordinal);
            findings.AddRange(entries.Where(entry => !mappedKeys.Contains(entry.Key)).Select(entry => entry.Key).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
                .Select(key => $"{key} is in TableOwnership but no table of the database model has that name. Delete the entry, or fix its name."));

            return findings;
        }
    }

    /// <summary>Made-up tables and catalogues for the rows that prove the rule can fail.</summary>
    internal static class MadeUpTables
    {
        public static MappedTable ABookshelf { get; } = new("Shop.Domain.Bookshelf", "Shop.Domain");

        public static MappedTable ALedgerInTheAlphaModule { get; } = new("Shop.Modules.Alpha.Domain.Ledger", string.Join('.', "Lighthouse", "Backend", "Modules", "Alpha", "Domain"));

        public static MappedTable AnEntityOutsideEveryModule { get; } = new("Shop.Infrastructure.Heartbeat", "Shop.Infrastructure");
    }
}
