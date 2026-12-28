using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// How the test selection strings read, taken from the files that hold them. A clause that leaves tests out fails
    /// nothing, because dotnet test stays green on whatever the filter still selects. How NUnit reads the same strings
    /// was checked by hand, so this pins the logic and the text, not the test adapter.
    /// </summary>
    [TestFixture]
    public partial class TestSelectionClauseTest
    {
        private const string CiWorkflow = ".github/workflows/ci_backend.yml";

        private const string FastScript = "Lighthouse.Backend/Test-Fast.ps1";

        private const string RunSettings = "Lighthouse.Backend/Lighthouse.Backend.Tests/lighthouse.runsettings";

        private const string CoverageScript = "Lighthouse.Backend/Test-Coverage.ps1";

        private const string AlwaysOnClause = "Category!=Integration|(Category!=JiraIntegration&Category!=AdoIntegration&Category!=LinearIntegration&Category!=ServiceNowIntegration&Category!=GithubIntegration)";

        private const string GuardedIntegrationClause = "(Category=Integration&Category!=UsageDataCanary&Category!=GithubIntegration)";

        internal static readonly string[] Connectors = ["JiraIntegration", "AdoIntegration", "LinearIntegration", "ServiceNowIntegration", "GithubIntegration"];

        [GeneratedRegex(@"parts\s*=\s*\(\s*[""']([^""']+)[""']\s*\)", RegexOptions.CultureInvariant)]
        private static partial Regex FirstPartOfTheFilter();

        [GeneratedRegex(@"\(Category=Integration[^""')]*\)", RegexOptions.CultureInvariant)]
        private static partial Regex ClauseThatAddsIntegrationTests();

        [GeneratedRegex(@"(?:Test)?Category=Integration\b(?!&Category!=UsageDataCanary&Category!=GithubIntegration\))", RegexOptions.CultureInvariant)]
        private static partial Regex BareIntegrationTerm();

        [GeneratedRegex(@"parts\s*\+=\s*\(?""?\(Category=Integration&Category!=UsageDataCanary&Category!=GithubIntegration\)", RegexOptions.CultureInvariant)]
        private static partial Regex AddsTheGuardedClause();

        [GeneratedRegex(@"parts\s*\+=\s*\(?[""']Category=(\w+)[""']", RegexOptions.CultureInvariant)]
        private static partial Regex AddsAConnectorsClause();

        [GeneratedRegex(@"Category!=(\w+)", RegexOptions.CultureInvariant)]
        private static partial Regex CategoryLeftOut();

        [GeneratedRegex(@"\$(?:fastFilter|Filter)\s*=\s*'([^']+)'", RegexOptions.CultureInvariant)]
        private static partial Regex FilterOfAScript();

        [GeneratedRegex(@"<#.*?#>", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
        private static partial Regex HelpText();

        // Steps over whole strings, so a hint that only prints a --filter is not taken for one that dotnet gets.
        [GeneratedRegex(@"^(?:[^'""#\r\n]|'[^'\r\n]*'|""[^""\r\n]*"")*?(?:['""]--filter['""]\s*,|--filter)[\s=:]*(?<value>""[^\r\n]*?\$fastFilter[^""\r\n]*""|[^\s,)]+)", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
        private static partial Regex FilterHandedToDotnet();

        [GeneratedRegex(@"^""(?<choice>\(.+\))&\$fastFilter""$", RegexOptions.CultureInvariant)]
        private static partial Regex ChoiceAndTheFastFilter();

        [Test]
        public void TheConnectorListIsWhatTheClauseInCiLeavesOut()
        {
            var leftOut = CategoryLeftOut().Matches(AlwaysOnClauseInCi()).Select(match => match.Groups[1].Value).Where(category => category != "Integration");

            Assert.That(
                Connectors,
                Is.EquivalentTo(leftOut),
                "The clause in " + CiWorkflow + " decides what a connector is, and the tier guard takes its connectors from this list. Make the list match the clause.");
        }

        [Test]
        public void TheAlwaysOnClauseKeepsRegularAndHostedTests()
        {
            var clause = AlwaysOnClauseInCi();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Clause.Selects(clause), Is.True, "A regular test has no category.");
                Assert.That(Clause.Selects(clause, "Integration"), Is.True, "A hosted test carries Integration alone.");
            }
        }

        [TestCase("JiraIntegration")]
        [TestCase("AdoIntegration")]
        [TestCase("LinearIntegration")]
        [TestCase("ServiceNowIntegration")]
        [TestCase("GithubIntegration")]
        public void TheAlwaysOnClauseLeavesOutALiveTest(string connector)
        {
            Assert.That(Clause.Selects(AlwaysOnClauseInCi(), "Integration", connector), Is.False);
        }

        [TestCase("JiraIntegration")]
        [TestCase("AdoIntegration")]
        public void TheAlwaysOnClauseKeepsAnOfflineTestOfAMixedClass(string connector)
        {
            Assert.That(Clause.Selects(AlwaysOnClauseInCi(), connector), Is.True);
        }

        [Test]
        public void TheFiveConnectorsAloneWouldDropAnOfflineTestOfAMixedClass()
        {
            const string WrongClause = "Category!=JiraIntegration&Category!=AdoIntegration&Category!=LinearIntegration&Category!=ServiceNowIntegration&Category!=GithubIntegration";

            Assert.That(Clause.Selects(WrongClause, "JiraIntegration"), Is.False);
        }

        [Test]
        public void TheOldClauseWouldDropAHostedTest()
        {
            Assert.That(Clause.Selects("Category!=Integration", "Integration"), Is.False);
        }

        [Test]
        public void AForceFullRunTakesEverythingButTheCanaryAndTheLiveGithubTests()
        {
            var alwaysOn = AlwaysOnClauseInCi();
            var guarded = GuardedIntegrationClauseInCi();
            var forceFull = $"{alwaysOn}|{guarded}";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Clause.Selects(forceFull), Is.True, "A regular test.");
                Assert.That(Clause.Selects(forceFull, "Integration"), Is.True, "A hosted test.");
                Assert.That(Clause.Selects(forceFull, "JiraIntegration"), Is.True, "An offline test of a mixed class.");
                Assert.That(Clause.Selects(forceFull, "Integration", "JiraIntegration"), Is.True, "A live test.");
                Assert.That(Clause.Selects(forceFull, "Integration", "GithubIntegration"), Is.False, "A live GitHub test: a shared path says nothing about it.");
                Assert.That(Clause.Selects(forceFull, "Integration", "UsageDataCanary", "JiraIntegration"), Is.False, "The canary, with its connector.");
                Assert.That(Clause.Selects(guarded, "Integration", "UsageDataCanary"), Is.False, "The canary, by the second half.");
                Assert.That(Clause.Selects(alwaysOn, "Integration", "UsageDataCanary"), Is.True, "Without a connector the first half keeps the canary, so the canary has to carry one.");
            }
        }

        [TestCase("JiraIntegration")]
        [TestCase("AdoIntegration")]
        [TestCase("LinearIntegration")]
        [TestCase("ServiceNowIntegration")]
        [TestCase("GithubIntegration")]
        public void AConnectorsClauseJoinedOnTakesThatConnectorsLiveTestsAlone(string connector)
        {
            var workflow = ReadFromRepository(CiWorkflow);
            var term = $"Category={connector}";
            var joined = $"{AlwaysOnClauseInCi()}|{term}";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workflow, Does.Contain($"parts+=(\"{term}\")"));
                Assert.That(Clause.Selects(joined, "Integration", connector), Is.True);
                Assert.That(Connectors.Where(other => other != connector && Clause.Selects(joined, "Integration", other)), Is.Empty);
            }
        }

        [TestCase(CiWorkflow)]
        [TestCase("Scripts/test-selection/test-build-filter.sh")]
        public void EveryPlaceHoldsTheSameText(string place)
        {
            var text = ReadFromRepository(place);
            var alwaysOnClauses = FirstPartOfTheFilter().Matches(text).Select(match => match.Groups[1].Value);
            var integrationClauses = ClauseThatAddsIntegrationTests().Matches(text).Select(match => match.Value);
            var connectorClauses = AddsAConnectorsClause().Matches(text).Select(match => match.Groups[1].Value);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(alwaysOnClauses, Is.Not.Empty.And.All.EqualTo(AlwaysOnClause));
                Assert.That(integrationClauses, Is.Not.Empty.And.All.EqualTo(GuardedIntegrationClause));
                Assert.That(AddsTheGuardedClause().Count(text), Is.EqualTo(1), "The full run is the one place that adds Integration tests, and it adds them guarded.");
                Assert.That(connectorClauses, Is.EquivalentTo(Connectors));
                Assert.That(BareIntegrationTerm().IsMatch(text), Is.False, "NUnit may run an explicit test a filter selects directly, so an unguarded Integration term may run the Explicit probes.");
            }
        }

        [Test]
        public void TheFastScriptLeavesOutIntegrationAndEveryConnector()
        {
            var filter = FilterOf(FastScript);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Clause.Selects(filter), Is.True, "A regular test has no category.");
                Assert.That(Clause.Selects(filter, "Integration"), Is.False, "A hosted test carries Integration alone.");
                Assert.That(Connectors.Where(connector => Clause.Selects(filter, connector)), Is.Empty, "Connectors the fast filter would still select.");
            }
        }

        [Test]
        public void ChosenTestsStayInsideTheFastFilter()
        {
            var filters = FiltersHandedToDotnet(HelpText().Replace(ReadFromRepository(FastScript), string.Empty));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filters.Where(JoinsAChoiceToTheFastFilter), Is.Not.Empty, $"{FastScript} hands dotnet no chosen tests, so it can only run the whole fast set. Hand it \"(<chosen terms>)&$fastFilter\".");
                Assert.That(
                    filters.Where(filter => filter != "$fastFilter" && !JoinsAChoiceToTheFastFilter(filter)),
                    Is.Empty,
                    "These filters can reach hosted tests and real trackers, because & binds tighter than |. Hand dotnet $fastFilter, \"(<chosen terms>)&$fastFilter\", or a variable that is only ever set to one of the two.");
            }
        }

        [Test]
        public void ARunThatMatchesNoTestFails()
        {
            var settings = XDocument.Parse(ReadFromRepository(RunSettings));

            var treatNoTestsAsError = settings.Root?.Element("RunConfiguration")?.Element("TreatNoTestsAsError")?.Value;

            Assert.That(
                treatNoTestsAsError,
                Is.EqualTo("true"),
                $"Without this setting dotnet test ends with 0 when a filter matches nothing, which reads as a pass. Set TreatNoTestsAsError to true under RunConfiguration in {RunSettings}.");
        }

        [Test]
        public void TheCoverageScriptLeavesOutEveryConnectorByDefault()
        {
            var filter = FilterOf(CoverageScript);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Clause.Selects(filter), Is.True, "A regular test has no category.");
                Assert.That(Clause.Selects(filter, "Integration"), Is.True, "A hosted test carries Integration alone.");
                Assert.That(Connectors.Where(connector => Clause.Selects(filter, connector)), Is.Empty, "Connectors the default coverage filter would still select.");
            }
        }

        private static List<string> FiltersHandedToDotnet(string script)
        {
            return FilterHandedToDotnet().Matches(script).SelectMany(match => WhatIsBehind(match.Groups["value"].Value, script)).ToList();
        }

        private static IEnumerable<string> WhatIsBehind(string filter, string script)
        {
            var assigned = Regex.Matches(script, Regex.Escape(filter) + @"\s*\+?=\s*(?<value>[^\r\n]+)", RegexOptions.CultureInvariant);
            return filter == "$fastFilter" || assigned.Count == 0 ? [filter] : assigned.Select(match => match.Groups["value"].Value.Trim());
        }

        private static bool JoinsAChoiceToTheFastFilter(string filter)
        {
            var join = ChoiceAndTheFastFilter().Match(filter);
            return join.Success && IsOnePairOfBrackets(join.Groups["choice"].Value);
        }

        private static bool IsOnePairOfBrackets(string text)
        {
            var open = 0;
            for (var index = 0; index < text.Length; index++)
            {
                open += text[index] switch { '(' => 1, ')' => -1, _ => 0 };
                if (open == 0)
                {
                    return index == text.Length - 1;
                }
            }

            return false;
        }

        private static string FilterOf(string script)
        {
            var filter = FilterOfAScript().Match(ReadFromRepository(script));
            Assert.That(filter.Success, Is.True, $"No filter found in {script}.");

            // The scripts write TestCategory where the workflow writes Category, and the adapter takes both for a test's categories.
            return filter.Groups[1].Value.Replace("TestCategory", "Category", StringComparison.Ordinal);
        }

        private static string AlwaysOnClauseInCi()
        {
            return AlwaysOnClauseIn(ReadFromRepository(CiWorkflow));
        }

        private static string AlwaysOnClauseIn(string text)
        {
            return FirstPartOfTheFilter().Match(text).Groups[1].Value;
        }

        private static string GuardedIntegrationClauseInCi()
        {
            return ClauseThatAddsIntegrationTests().Match(ReadFromRepository(CiWorkflow)).Value;
        }

        private static string ReadFromRepository(string place)
        {
            return File.ReadAllText(Path.Combine(FindRepositoryRoot(), place.Replace('/', Path.DirectorySeparatorChar)));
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

        /// <summary>
        /// Reads =, !=, &amp;, | and parentheses over the categories of one test, with &amp; binding tighter than |.
        /// </summary>
        private sealed partial class Clause
        {
            private const string Excludes = "Category!=";
            private const string Includes = "Category=";

            private readonly string[] tokens;
            private readonly HashSet<string> categories;
            private int position;

            private Clause(string text, string[] categories)
            {
                tokens = Token().Matches(text).Select(match => match.Value).ToArray();
                this.categories = [.. categories];

                if (string.Concat(tokens) != text)
                {
                    throw new FormatException($"Holds something other than category terms: {text}");
                }
            }

            public static bool Selects(string text, params string[] categories)
            {
                var clause = new Clause(text, categories);
                var selected = clause.ReadAnyOf();

                if (clause.position != clause.tokens.Length)
                {
                    throw new FormatException($"Stopped reading before the end: {text}");
                }

                return selected;
            }

            [GeneratedRegex(@"\(|\)|&|\||Category!?=\w+", RegexOptions.CultureInvariant)]
            private static partial Regex Token();

            private bool ReadAnyOf()
            {
                var selected = ReadAllOf();
                while (Takes("|"))
                {
                    var next = ReadAllOf();
                    selected = selected || next;
                }

                return selected;
            }

            private bool ReadAllOf()
            {
                var selected = ReadTerm();
                while (Takes("&"))
                {
                    var next = ReadTerm();
                    selected = selected && next;
                }

                return selected;
            }

            private bool ReadTerm()
            {
                if (Takes("("))
                {
                    var selected = ReadAnyOf();
                    return Takes(")") ? selected : throw new FormatException("A parenthesis is not closed.");
                }

                var term = tokens[position++];
                return term.StartsWith(Excludes, StringComparison.Ordinal)
                    ? !categories.Contains(term[Excludes.Length..])
                    : categories.Contains(term[Includes.Length..]);
            }

            private bool Takes(string token)
            {
                if (position >= tokens.Length || tokens[position] != token)
                {
                    return false;
                }

                position++;
                return true;
            }
        }
    }
}
