using System.Text.RegularExpressions;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The timing report in Scripts/test-timings has tests of its own that name a few classes of this project as examples.
    /// They run only in CI, after the whole suite, so a deleted or moved example would show up there first.
    /// </summary>
    [TestFixture]
    public partial class TimingReportExamplesExistTest
    {
        private const string TestsOfTheReport = "Scripts/test-timings/tests/test_trx_to_csv.py";

        [GeneratedRegex(@"ANCHORS = \{(.*?)\n    \}", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
        private static partial Regex ListOfExamples();

        [GeneratedRegex(@"""\s*\r?\n\s*f?""", RegexOptions.CultureInvariant)]
        private static partial Regex SplitLiteral();

        [GeneratedRegex(@"\{TESTS\}((?:\.\w+)+)", RegexOptions.CultureInvariant)]
        private static partial Regex ExampleClass();

        [Test]
        public void Every_example_class_of_the_timing_report_exists()
        {
            var list = ListOfExamples().Match(File.ReadAllText(Path.Combine(FindRepositoryRoot(), TestsOfTheReport))).Groups[1].Value;
            var examples = ExampleClass().Matches(SplitLiteral().Replace(list, string.Empty))
                .Select(match => typeof(TimingReportExamplesExistTest).Assembly.GetName().Name + match.Groups[1].Value)
                .ToList();

            var missing = examples.Where(name => typeof(TimingReportExamplesExistTest).Assembly.GetType(name) is null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(examples, Is.Not.Empty, $"No example class was found in {TestsOfTheReport}. The list there changed its form; read it the new way here.");
                Assert.That(missing, Is.Empty, $"{TestsOfTheReport} uses these classes as examples, and they are gone. Name another class of the same kind there.");
            }
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.Backend", "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Could not locate the repository root above Lighthouse.Backend/Lighthouse.sln.");
            return directory!.FullName;
        }
    }
}
