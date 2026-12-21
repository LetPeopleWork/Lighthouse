using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>Which defaults of a connection name which of its fields, each called the way the admin knows it.</summary>
    public sealed class DefaultsNamingFields(ITerminologyService terminologyService, IOrganisationStructureQuery? structureQuery = null)
    {
        public async Task<IReadOnlyList<DefaultNamingAField>> On(WorkTrackingSystemConnection connection, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(connection);
            var terms = OwnerTerms.From(terminologyService.GetAll());
            var structure = await StructureRead.Of(structureQuery, cancellationToken);
            return [.. OfTheTeamsAndPortfolios(connection, terms), .. OfTheLevelsAboveThePortfolios(connection, structure, terms)];
        }

        private static IEnumerable<DefaultNamingAField> OfTheTeamsAndPortfolios(WorkTrackingSystemConnection connection, OwnerTerms terms)
            => ConnectionFieldDefaults.All.SelectMany(fieldDefault => fieldDefault.FieldsOn(connection).Select(field => new DefaultNamingAField(
                $"{OwnerTerms.PossessiveOfPlural(terms.PluralFor(fieldDefault.HeldFor))} {fieldDefault.NameIn(terms)}", field)));

        // The Teams' and the Portfolios' levels keep their defaults in step with the defaults per kind named above, so
        // only the levels above them are read from their own rows.
        private static IEnumerable<DefaultNamingAField> OfTheLevelsAboveThePortfolios(WorkTrackingSystemConnection connection, StructureRead structure, OwnerTerms terms)
            => connection.DefaultsByLevel
                .Where(stored => stored.Level != LevelId.Team && stored.Level != LevelId.Portfolio)
                .SelectMany(stored => Enum.GetValues<SharedSetting>().SelectMany(setting => LevelDefaultValue.StoredIn(setting, stored.Values).FieldIds()
                    .Select(field => new DefaultNamingAField(LevelInEdit.LevelsOwn(structure.UnitPluralOf(stored.Level), setting, terms), field))));
    }
}
