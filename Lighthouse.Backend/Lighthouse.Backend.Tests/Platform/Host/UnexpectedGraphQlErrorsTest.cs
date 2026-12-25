using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Platform.Host
{
    /// <summary>Which operation name the log repeats. A caller chooses the name, so only a real one is kept.</summary>
    [TestFixture]
    public class UnexpectedGraphQlErrorsTest
    {
        [TestCase("UnitReports")]
        [TestCase("_unitReports2")]
        [TestCase("a234567890b234567890c234567890d234567890e234567890f234567890g234567890h234567890i234567890j234567890", TestName = "A name of exactly 100 characters stands in the log")]
        public void An_operation_name_stands_in_the_log_as_sent(string name)
        {
            Assert.That(UnexpectedGraphQlErrors.SafeToLog(name), Is.EqualTo(name), "WHAT: the log would not name this operation. WHY: an operator finds the failing screen by it. HOW: keep a name of letters, digits and underscores that starts with no digit and has at most 100 characters.");
        }

        [TestCase("a234567890b234567890c234567890d234567890e234567890f234567890g234567890h234567890i234567890j2345678901", TestName = "A name of 101 characters is unnamed")]
        [TestCase("Unit\nReports", TestName = "A name with a line break inside is unnamed")]
        [TestCase("UnitReports\n", TestName = "A name with a line break at its end is unnamed")]
        [TestCase("UnitReports\r\n", TestName = "A name with a Windows line break at its end is unnamed")]
        [TestCase("Unit Reports", TestName = "A name with a space is unnamed")]
        [TestCase("2ndReports", TestName = "A name that starts with a digit is unnamed")]
        [TestCase("UnitR\u00e9ports", TestName = "A name with a letter outside ASCII is unnamed")]
        [TestCase("", TestName = "An empty name is unnamed")]
        [TestCase(null, TestName = "A request without a name is unnamed")]
        public void Any_other_operation_name_is_unnamed_in_the_log(string? name)
        {
            Assert.That(UnexpectedGraphQlErrors.SafeToLog(name), Is.EqualTo("unnamed"), "WHAT: the log would take this text as it was sent. WHY: with a line break or endless text a caller could forge or flood log entries. HOW: write unnamed unless the whole text, to its very end, is a GraphQL name of at most 100 characters.");
        }
    }
}
