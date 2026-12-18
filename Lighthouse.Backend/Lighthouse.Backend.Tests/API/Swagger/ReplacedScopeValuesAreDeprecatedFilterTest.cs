namespace Lighthouse.Backend.Tests.API.Swagger
{
    [TestFixture]
    public class ReplacedScopeValuesAreDeprecatedFilterTest
    {
        [Test]
        public void The_document_names_the_old_scope_kinds_and_admin_roles_deprecated_in_their_enum_description()
        {
            var fixture = OpenApiDocumentFixture.Build();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    fixture.Schema("PermissionScopeType")?["description"]?.GetValue<string>(),
                    Is.EqualTo("Deprecated values: Team and Portfolio. Send the unit's Level with its number; Team names only the leaf level and Portfolio only an upper level."),
                    "WHAT: the scope kind's schema does not say Team and Portfolio are deprecated. WHY: the values are still read for older clients, so they cannot carry [Obsolete], and a client generator reads only the description. HOW: describe the deprecated values on the enum's schema.");
                Assert.That(
                    fixture.Schema("UserRole")?["description"]?.GetValue<string>(),
                    Is.EqualTo("Deprecated values: TeamAdmin and PortfolioAdmin. Send UnitAdmin, which is the admin of a unit on any level."),
                    "WHAT: the role's schema does not say TeamAdmin and PortfolioAdmin are deprecated. WHY: as above, for the old admin roles. HOW: describe the deprecated values on the enum's schema.");
            }
        }
    }
}
