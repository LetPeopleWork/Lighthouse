using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>A workflow file read from a folder on this machine is told about that folder, as there is no repository.</summary>
    [TestFixture]
    public class WorkflowFileInAFolderTest
    {
        [TestCase("{ paths: [../../cards] }", "the folder '../../cards' is outside the connected folder")]
        [TestCase("{ repo: acme/payments }", "it keeps cards in the repository 'acme/payments', and Lighthouse reads only the connected folder, without `repo`")]
        public void APlaceThatIsNotRead_IsComparedWithTheConnectedFolder(string source, string reason)
        {
            var verdict = WorkflowFile.From(WorkflowFileAt(TheWorkflowPath, $"key: LH1\n{States}sources: [{source}]"), branch: null);

            Assert.That((verdict as WorkflowFileVerdict.Refused)?.Message, Does.Contain(reason));
        }
    }
}
