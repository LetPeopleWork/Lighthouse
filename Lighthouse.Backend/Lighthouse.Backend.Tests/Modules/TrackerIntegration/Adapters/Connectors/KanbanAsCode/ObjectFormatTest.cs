using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>The expected IDs are the ones the git program gives a file that holds the line "hello".</summary>
    [TestFixture]
    public class ObjectFormatTest
    {
        private const string HelloInSha1 = "ce013625030ba8dba906f756967f9e9ca394464a";

        private const string HelloInSha256 = "2cf8d83d9ee29543b34a87727421fdecb7e3f3a183d337639025de576db9ebb4";

        [TestCase("sha1", HelloInSha1)]
        [TestCase("sha256", HelloInSha256)]
        public void AFile_HasTheIdGitGivesIt(string name, string id)
        {
            var format = ObjectFormat.Named(name);

            Assert.That(format.TextOf(format.IdOf("blob", "hello\n"u8)), Is.EqualTo(id));
        }

        [TestCase("sha1", HelloInSha1)]
        [TestCase("sha256", HelloInSha256)]
        public void AnIdInAnAnswer_IsTheSameAsTheComputedOne(string name, string id)
        {
            var format = ObjectFormat.Named(name);

            Assert.That(format.IdIn(Encoding.ASCII.GetBytes(id)), Is.EqualTo(format.IdOf("blob", "hello\n"u8)));
        }

        [TestCase("sha1", HelloInSha256)]
        [TestCase("sha256", HelloInSha1)]
        [TestCase("sha1", "")]
        [TestCase("sha1", "ce013625030ba8dba906f756967f9e9ca394464g")]
        public void ATextThatIsNoIdOfThisFormat_IsRefused(string name, string text)
        {
            Refusals.AssertNotUnderstood(() => ObjectFormat.Named(name).IdIn(Encoding.ASCII.GetBytes(text)));
        }

        [Test]
        public void AFormatNobodyKnowsYet_IsRefused()
        {
            Refusals.AssertNotUnderstood(() => ObjectFormat.Named("sha512"));
        }
    }
}
