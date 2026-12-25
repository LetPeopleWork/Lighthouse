namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>A mistake of the caller is told to the caller. It is no failure of Lighthouse, so it raises no alarm in the log.</summary>
    [TestFixture]
    public class CallersMistakeOverGraphQlTest : GraphQlAtThePortTest
    {
        private const long LargerThanAnyUnitNumber = 99999999999;

        [Test]
        public async Task A_number_out_of_range_in_the_query_is_not_logged_as_a_failure()
        {
            await GivenAccessRulesAreOn();

            var answer = await WhenAsked(Alex, $"{{ unit(level: 1, number: {LargerThanAnyUnitNumber}) {{ number }} }}");

            ThenOnlyTheCallerHearsOfIt(answer);
        }

        [Test]
        public async Task A_number_out_of_range_in_the_variables_is_not_logged_as_a_failure()
        {
            await GivenAccessRulesAreOn();

            var answer = await WhenAsked(Alex, ReportsOfOneUnit, new Dictionary<string, object?> { ["level"] = 1, ["number"] = LargerThanAnyUnitNumber });

            ThenOnlyTheCallerHearsOfIt(answer);
        }

        [Test]
        public async Task A_refused_read_is_not_logged_as_a_failure()
        {
            await GivenAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7);

            var answer = await WhenAsked(Ines, ReportsOfOneUnit, new Dictionary<string, object?> { ["level"] = unit.Level.ToNumber(), ["number"] = unit.Number });

            ThenOnlyTheCallerHearsOfIt(answer);
        }

        private void ThenOnlyTheCallerHearsOfIt(string answer)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Does.Contain("\"errors\""), "WHAT: the caller is not told what was wrong. WHY: only the caller can correct it. HOW: leave the error in the answer.");
                Assert.That(ErrorsLogged, Is.Empty, "WHAT: a mistake of the caller is logged as a failure of Lighthouse. WHY: any caller could fill the log with false alarms. HOW: log it below the level of an error, or not at all.");
            }
        }
    }
}
