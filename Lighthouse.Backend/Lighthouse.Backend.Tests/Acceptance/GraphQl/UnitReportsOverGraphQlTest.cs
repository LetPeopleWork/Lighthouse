using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// The reports of a unit as a client reads them from the GraphQL schema: whoever may read the unit sees exactly its own
    /// reports, on any level; whoever may not is told the same whether or not the unit exists; and a number that names no
    /// unit on the level asked is not found, never answered with the unit of that number on another level.
    /// </summary>
    [TestFixture]
    public class UnitReportsOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string NotFound = "unit null, refused with not-found";

        private const string NotAllowed = "unit null, refused with not-allowed";

        private static readonly string[] TheOwnReportsOfEach =
        [
            "level 1 number 7: [Leaf start, Leaf later]",
            "level 2 number 7: [Second level start]",
            "level 3 number 8: [Third level start]",
            "level 3 number 9: []",
        ];

        private const int ANumberNoUnitHas = 987_654;

        private const string Internals = "SQLite Error 10: disk I/O error in /srv/lighthouse/data.db";

        private static readonly Dictionary<string, object?> TheFirstUnit = new() { ["level"] = 1, ["number"] = 7 };

        [Test]
        public async Task A_reader_of_units_on_three_levels_sees_the_own_reports_of_each()
        {
            await GivenAccessRulesAreOn();
            await GivenInesMayRead(await GivenAUnit(1, 7, new ReportToStore(1, "Leaf start"), new ReportToStore(2, "Leaf later")));
            await GivenInesMayRead(await GivenAUnit(2, 7, new ReportToStore(3, "Second level start")));
            await GivenInesMayRead(await GivenAUnit(3, 8, new ReportToStore(4, "Third level start")));
            await GivenInesMayRead(await GivenAUnit(3, 9));

            string[] said =
            [
                WhatItSays(await WhenTheReportsAreAsked(Ines, 1, 7)),
                WhatItSays(await WhenTheReportsAreAsked(Ines, 2, 7)),
                WhatItSays(await WhenTheReportsAreAsked(Ines, 3, 8)),
                WhatItSays(await WhenTheReportsAreAsked(Ines, 3, 9)),
            ];

            Assert.That(said, Is.EqualTo(TheOwnReportsOfEach), "WHAT: a unit's list is refused, or holds other reports than the ones stored for it. WHY: whoever may read a unit sees exactly its reports, on every level, also where another level has a unit of the same number. HOW: check the read right on the level asked, and read the list by level and number together.");
        }

        [TestCase(1, 2)]
        [TestCase(2, 1)]
        [TestCase(3, 1)]
        public async Task Someone_who_may_not_read_a_unit_is_told_the_same_whether_or_not_it_exists(int level, int levelInesMayRead)
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(level, 7, new ReportToStore(1, "Not for Ines"));
            await GivenInesMayRead(await GivenAUnit(levelInesMayRead, 7));

            var stored = await WhenTheReportsAreAsked(Ines, level, 7);
            var missing = await WhenTheReportsAreAsked(Ines, level, ANumberNoUnitHas);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatItSays(stored), Is.EqualTo(NotAllowed), $"WHAT: Ines, who may read number 7 on level {levelInesMayRead} but not on level {level}, was answered {stored}. WHY: a right belongs to one unit, and another level can have a unit of the same number. HOW: check the read right on the level asked before anything is read, and answer unit null with the code not-allowed.");
                Assert.That(stored, Is.EqualTo(missing.Replace($"{ANumberNoUnitHas}", "7", StringComparison.Ordinal)), "WHAT: a stored unit and a number no unit has are refused with different texts. WHY: the difference tells somebody without the right which units exist. HOW: refuse before looking the unit up, with one and the same message, path and extensions.");
            }
        }

        [TestCase(1, 2, TestName = "A number stored only on level 1 is not found on level 2")]
        [TestCase(2, 1, TestName = "A number stored only on level 2 is not found on level 1")]
        [TestCase(2, 3, TestName = "A number stored only on level 2 is not found on level 3")]
        [TestCase(1, 0, TestName = "Level 0 names no level, so nothing is found there")]
        [TestCase(1, -1, TestName = "Level -1 names no level, so nothing is found there")]
        public async Task A_number_that_names_no_unit_on_the_level_asked_is_not_found(int storedOn, int askedOn)
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(storedOn, 7, new ReportToStore(1, "Of the unit on the other level"));

            var answer = await WhenTheReportsAreAsked(Alex, askedOn, 7);

            Assert.That(WhatItSays(answer), Is.EqualTo(NotFound), $"WHAT: level {askedOn} number 7, which only level {storedOn} has, was answered {answer}. WHY: a number belongs to its level; another level's unit must never stand in for it. HOW: with the read right, ask whether a unit of this level and number exists, and answer unit null with the code not-found when it does not.");
        }

        [Test]
        public async Task With_access_rules_off_and_nobody_signed_in_every_stored_unit_is_read_and_a_missing_one_is_not_found()
        {
            GivenAccessRulesAreOffAndNoPremiumLicence();
            await GivenAUnit(1, 7, new ReportToStore(1, "The one free report"));

            var stored = await WhenAsked(Nobody, ReportsOfOneUnit, TheFirstUnit);
            var missing = await WhenTheReportsAreAsked(Nobody, 1, ANumberNoUnitHas);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatItSays(stored), Is.EqualTo("level 1 number 7: [The one free report]"), "WHAT: an instance without access rules refuses a unit's reports. WHY: where no access rules are in force, everybody reads every unit, as over REST. HOW: ask the access service, which knows whether rules are in force, and demand no signed-in person of its own.");
                Assert.That(stored, Does.Contain("\"reportCreation\":{\"blockedByLimit\":false,\"freeLimit\":1}"), "WHAT: the one free Then & Now report says that no report can be made, or the free limit is missing. WHY: the limit counts each type on its own, and another type is still free. HOW: answer that the limit blocks only once every type is used up.");
                Assert.That(WhatItSays(missing), Is.EqualTo(NotFound), "WHAT: a number no unit has is not answered as not found. WHY: everybody may read here, so a missing unit is missing. HOW: answer not-found once the right is there.");
            }
        }

        [Test]
        public async Task The_list_and_the_refusal_are_the_sample_answers_the_frontend_is_tested_with()
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(3, 12,
                new ReportToStore(4, "Engagement start"),
                new ReportToStore(5, "Before the reorganisation") { CreatedOn = new DateOnly(2026, 9, 15), ThenStartsOn = new DateOnly(2024, 1, 1) },
                new ReportToStore(9, "Made by a later version") { CreatedOn = new DateOnly(2026, 9, 30), Template = "signal" });

            var asked = new Dictionary<string, object?> { ["level"] = 3, ["number"] = 12 };

            var list = await WhenAsked(Alex, ReportsOfOneUnit, asked);
            var refusal = await WhenAsked(Ines, ReportsOfOneUnit, asked);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list + "\n", Is.EqualTo(TheSample("unit-reports-answer.json")), "WHAT: the list differs from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, order and formats of the sample, or change the sample together with the frontend.");
                Assert.That(refusal + "\n", Is.EqualTo(TheSample("not-allowed-answer.json")), "WHAT: the refusal differs from the sample the frontend's tests read. WHY: the screen finds the no-access text by the code in that sample. HOW: give the refusal of the sample, or change the sample together with the frontend.");
            }
        }

        [Test]
        public async Task The_reports_of_a_unit_stay_closed_when_another_way_leads_to_the_unit()
        {
            await GivenAccessRulesAreOn(moreSchema: schema => schema.AddTypeExtension<AnotherWayToAUnit>());
            await GivenAUnit(2, 7, new ReportToStore(1, "Not for Ines"));
            await GivenInesMayRead(await GivenAUnit(1, 7));
            const string query = "{ unitByAnotherWay { reports { reports { name } } } }";

            var reader = await WhenAsked(Alex, query);
            var stranger = await WhenAsked(Ines, query);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reader, Does.Contain("Not for Ines").And.Not.Contain("errors"), $"WHAT: Alex, who may read every unit, was answered {reader}. WHY: a unit's reports are read through whichever field leads to the unit. HOW: let the reports field take level and number from the unit it sits on.");
                Assert.That(stranger, Does.Contain("not-allowed").And.Not.Contain("Not for Ines"), $"WHAT: Ines reached the reports of a unit she may not read: {stranger}. WHY: a later field that hands out units must not open their reports. HOW: check the read right on the reports field itself, on the level of the unit it sits on.");
            }
        }

        [Test]
        public async Task What_may_be_created_stays_closed_when_another_way_leads_to_the_unit()
        {
            await GivenAccessRulesAreOn(moreSchema: schema => schema.AddTypeExtension<AnotherWayToAUnit>());
            await GivenAUnit(2, 7, new ReportToStore(1, "Not for Ines"));
            await GivenInesMayRead(await GivenAUnit(1, 7));

            var stranger = await WhenAsked(Ines, "{ unitByAnotherWay { reportCreation { blockedByLimit } } }");

            Assert.That(stranger, Does.Contain("not-allowed").And.Not.Contain("\"blockedByLimit\":"), $"WHAT: Ines read what may still be created for a unit she may not read: {stranger}. WHY: it tells how many reports the unit has. HOW: check the read right on that field itself.");
        }

        [Test]
        public async Task A_unit_deleted_while_what_may_be_created_is_read_is_not_found()
        {
            // A look-up that finds nothing is a unit that went away after the request had found it.
            await GivenAccessRulesAreOn(services => services.AddSingleton(Mock.Of<IReportOwnerLookup>()));
            await GivenAUnit(1, 7);

            var answer = await WhenAsked(Alex, "query Limit($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reportCreation { blockedByLimit freeLimit } } }", TheFirstUnit);

            Assert.That(WhatItSays(answer), Is.EqualTo(NotFound), $"WHAT: what may be created for a unit that is gone by now was answered {answer}. WHY: an answer would offer to create a report for a unit that is not there; the list answers not found too. HOW: turn the not-found of that question into unit null with the code not-found.");
        }

        [Test]
        public async Task A_unit_deleted_while_its_list_is_read_is_not_found()
        {
            var reports = ReportQueriesListing(ReportOutcome<ReportList>.NotFound());
            await GivenAccessRulesAreOn(services => services.AddSingleton(reports.Object));
            await GivenAUnit(1, 7);

            var answer = await WhenAsked(Alex, ReportsListedOfOneUnit, TheFirstUnit);

            Assert.That(WhatItSays(answer), Is.EqualTo(NotFound), $"WHAT: the list of a unit that is gone by now was answered {answer}. WHY: an empty list would say the unit is there and has no reports. HOW: turn the not-found of the list into unit null with the code not-found.");
        }

        [Test]
        public async Task An_unexpected_failure_shows_no_internals_and_leaves_its_cause_in_the_log()
        {
            var reports = new Mock<IReportQueries>();
            reports.Setup(queries => queries.List(It.IsAny<ReportOwner>())).Throws(new InvalidOperationException(Internals));
            await GivenAccessRulesAreOn(services => services.AddSingleton(reports.Object));
            await GivenAUnit(1, 7);

            var answer = await WhenAsked(Alex, ReportsListedOfOneUnit, TheFirstUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ListsRead(reports), Is.EqualTo(1), "WHAT: the list was not read, so nothing failed. WHY: the answer below must be the one a failure gives. HOW: read a unit's list through the report queries.");
                Assert.That(WhatItSays(answer), Does.StartWith("unit null, refused with").And.Not.Contain("not-allowed").And.Not.Contain("not-found"), $"WHAT: a failure was answered {answer}. WHY: the screen must show that the list could not be loaded, not that access is missing. HOW: answer unit null with one general error.");
                Assert.That(answer, Does.Not.Contain("SQLite").And.Not.Contain("InvalidOperation").And.Not.Contain("stackTrace"), $"WHAT: the answer shows internals: {answer}. WHY: paths and stack traces help an attacker and nobody else. HOW: leave exception details out in every environment.");
                Assert.That(ErrorsLogged, Has.Some.Contains(Internals), "WHAT: the cause is in no log entry. WHY: the answer hides it, so the log is the only place an operator finds it. HOW: log the exception as an error where the general error is made.");
                Assert.That(ErrorsLogged, Has.Exactly(1).StartsWith("GraphQL operation UnitReports failed unexpectedly at unit.reports "), $"WHAT: the log says {string.Join(" | ", ErrorsLogged)}. WHY: every screen asks the same address, so the name of the operation tells an operator which screen failed. HOW: name the operation and the field in the one entry of the failure.");
            }
        }

        [Test]
        public async Task The_lists_of_forty_units_are_answered_in_one_request_and_of_fifty_are_refused_before_anything_is_read()
        {
            var reports = ReportQueriesListing(ReportOutcome<ReportList>.Done(new ReportList([], false, 1)));
            await GivenAccessRulesAreOn(services => services.AddSingleton(reports.Object));
            await GivenAUnit(1, 7);

            var forty = await WhenAsked(Alex, TheListOfOneUnitAsked(times: 40));
            var readForForty = ListsRead(reports);
            var fifty = await WhenAsked(Alex, TheListOfOneUnitAsked(times: 50));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forty, Does.Not.Contain("errors"), $"WHAT: forty lists in one request were refused: {forty}. WHY: the limit stops abuse, not a page that shows many units. HOW: give the field unit and the reports of a unit a cost of ten each, and leave the limit at a thousand.");
                Assert.That(readForForty, Is.EqualTo(40), "WHAT: forty lists in one request were not all read. WHY: the refusal of fifty must be about their number. HOW: read each list asked.");
                Assert.That(JsonElement.Parse(fifty).TryGetProperty("errors", out _), Is.True, "WHAT: fifty lists in one request were answered. WHY: one request could make the server read every unit's reports. HOW: add the cost analysis to the schema and enforce its limit.");
                Assert.That(ListsRead(reports), Is.EqualTo(40), "WHAT: lists were read for the refused request. WHY: a refusal that comes after the work protects nothing. HOW: refuse on the cost of the query before it runs.");
            }
        }

        [Test]
        public async Task The_schema_does_not_describe_itself_to_a_caller()
        {
            await GivenAccessRulesAreOn();

            var described = await WhenAsked(Alex, "{ __schema { types { name } } }");
            var typeName = await WhenAsked(Alex, "{ __typename }");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(described, Does.Contain("errors").And.Not.Contain("__schema\":{"), "WHAT: a caller can read the whole schema. WHY: the committed schema file serves readers and tools, and a running instance need not hand it out. HOW: turn introspection off in every environment.");
                Assert.That(typeName, Is.EqualTo("""{"data":{"__typename":"Query"}}"""), "WHAT: the name of a type is refused too. WHY: clients read it to tell answers apart. HOW: turn off only the fields that describe the schema.");
            }
        }

        private static string TheListOfOneUnitAsked(int times)
        {
            var asked = Enumerable.Range(1, times).Select(place => $"ask{place}: unit(level: 1, number: 7) {{ level number reports {{ reports {{ id name templateKey createdOn thenRebuildable }} }} }}");
            return $"{{ {string.Join(' ', asked)} }}";
        }

        private static Mock<IReportQueries> ReportQueriesListing(ReportOutcome<ReportList> list)
        {
            var reports = new Mock<IReportQueries>();
            reports.Setup(queries => queries.List(It.IsAny<ReportOwner>())).Returns(list);
            return reports;
        }

        private static int ListsRead(Mock<IReportQueries> reports)
            => reports.Invocations.Count(asked => asked.Method.Name == nameof(IReportQueries.List));
    }
}
