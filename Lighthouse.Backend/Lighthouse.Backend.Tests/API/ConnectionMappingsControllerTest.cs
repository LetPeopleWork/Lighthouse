using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The words of the mapping routes' refusals, and what a request with a missing field hands the mapping. The wire
    /// contract pins the routes and the JSON names; this pins the text a caller reads and what to do about it.
    /// </summary>
    [TestFixture]
    public class ConnectionMappingsControllerTest
    {
        private const int ConnectionId = 4;

        private static IEnumerable<TestCaseData> WriteRefusals()
        {
            yield return Refusal(new MappingWriteOutcome.ConnectionNotFound(), StatusCodes.Status404NotFound, "connection-not-found", "Connection not found",
                "There is no connection 4, so it has no mapping. It may have been deleted meanwhile; load the connections again and pick one of them.");
            yield return Refusal(new MappingWriteOutcome.LevelNotFound(), StatusCodes.Status404NotFound, "level-not-found", "Level not found",
                "There is no level 99, so nothing on it was read or changed. Read the levels with GET api/latest/levels and name a level by the number in its level field.");
            yield return Refusal(new MappingWriteOutcome.TypeMissing(), StatusCodes.Status400BadRequest, "item-type-missing", "Item type missing",
                "The item type has no name, so nothing was changed. Give the type a name that is not blank and send it again.");
            yield return Refusal(new MappingWriteOutcome.AlreadyOnLevel("Story"), StatusCodes.Status409Conflict, "item-type-already-on-level", "Item type already on the level",
                "Story is already on this level, so nothing was added. A level lists each type once.");
            yield return Refusal(new MappingWriteOutcome.NotOnLevel("Spike"), StatusCodes.Status409Conflict, "item-type-not-on-level", "Item type not on the level",
                "Spike is not on this level, so nothing was removed. Load the mapping again and remove a type the level lists.");
            yield return Refusal(new MappingWriteOutcome.ConnectorUsesNoItemTypes(), StatusCodes.Status400BadRequest, "connector-uses-no-item-types", "Connector uses no item types",
                "Linear does not use types; nothing to map.");
            yield return Refusal(new MappingWriteOutcome.ChangedMeanwhile(), StatusCodes.Status409Conflict, "mapping-changed-meanwhile", "Mapping changed meanwhile",
                "The mapping or the units reading it changed since you looked. Load the mapping again and confirm.");
            yield return Refusal(new MappingWriteOutcome.LevelNotFilledByConnector(WorkTrackingSystems.ServiceNow, "Squad"), StatusCodes.Status409Conflict, "level-not-filled-by-connector", "Level not filled by the connector",
                "ServiceNow fills the levels up to the Squad level only, so this level takes no item types from this connection and nothing was changed. "
                + "Map types on the Squad level or a level below it, and read this level through a connection to a tracker that fills it.");
        }

        private static TestCaseData Refusal(MappingWriteOutcome outcome, int status, string code, string title, string detail)
            => new TestCaseData(outcome, status, code, title, detail).SetArgDisplayNames(outcome.GetType().Name);

        [TestCaseSource(nameof(WriteRefusals))]
        public async Task A_refused_write_says_why_and_what_to_do(MappingWriteOutcome outcome, int status, string code, string title, string detail)
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.Add(ConnectionId, new LevelId(99), "Story", "v1")).ReturnsAsync(outcome);

            var response = await Subject(administration).AddType(ConnectionId, 99, new ItemTypeAddRequest("Story", "v1"));

            var refusal = (ObjectResult)response;
            var problem = response.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.StatusCode, Is.EqualTo(status));
                Assert.That(problem?.Extensions["code"], Is.EqualTo(code));
                Assert.That(problem?.Title, Is.EqualTo(title));
                Assert.That(problem?.Detail, Is.EqualTo(detail));
            }
        }

        [Test]
        public async Task Reading_the_mapping_of_a_connection_that_does_not_exist_is_refused_with_its_number()
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.Read(ConnectionId)).ReturnsAsync(new MappingRead.ConnectionNotFound());

            var response = await Subject(administration).GetMapping(ConnectionId);

            Assert.That(response.Result.TheProblem()?.Detail, Does.StartWith("There is no connection 4, so it has no mapping."));
        }

        [Test]
        public async Task Reading_who_reads_a_type_on_a_level_that_does_not_exist_is_refused_naming_the_level()
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.ReadersOf(ConnectionId, new LevelId(99), "Story")).ReturnsAsync(new ReadersRead.LevelNotFound());

            var response = await Subject(administration).GetReaders(ConnectionId, 99, "Story");

            Assert.That(response.Result.TheProblem()?.Detail, Does.StartWith("There is no level 99, so nothing on it was read or changed."));
        }

        [Test]
        public async Task A_request_without_a_type_or_a_version_hands_the_mapping_empty_text_so_it_refuses_rather_than_fails()
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.ReadersOf(ConnectionId, LevelId.Team, string.Empty)).ReturnsAsync(new ReadersRead.Found([]));
            administration.Setup(each => each.Add(ConnectionId, LevelId.Team, string.Empty, string.Empty)).ReturnsAsync(new MappingWriteOutcome.TypeMissing());
            administration.Setup(each => each.Remove(ConnectionId, LevelId.Team, string.Empty, string.Empty, It.Is<IReadOnlyList<UnitId>>(units => units.Count == 0)))
                .ReturnsAsync(new MappingWriteOutcome.TypeMissing());
            var subject = Subject(administration);

            var readers = await subject.GetReaders(ConnectionId, 1, null);
            var added = await subject.AddType(ConnectionId, 1, new ItemTypeAddRequest(null, null));
            var removed = await subject.RemoveType(ConnectionId, 1, new ItemTypeRemovalRequest(null, null, null));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(readers.Result, Is.TypeOf<OkObjectResult>(), "WHAT: a readers read without a type was not asked with empty text.");
                Assert.That(added.TheProblem()?.Extensions["code"], Is.EqualTo("item-type-missing"), "WHAT: an add without a type or a version was not asked with empty text.");
                Assert.That(removed.TheProblem()?.Extensions["code"], Is.EqualTo("item-type-missing"),
                    "WHAT: a removal without a type, a version or confirmed units was not asked with empty text and no units.");
            }
        }

        private static IEnumerable<TestCaseData> CopyRefusals()
        {
            yield return CopyRefusal(new MappingWriteOutcome.SameConnection(), StatusCodes.Status400BadRequest, "same-connection", "Same connection",
                "The mapping cannot be copied from a connection onto itself, so nothing was changed. Pick another connection of the same kind of tracker as the source.");
            yield return CopyRefusal(new MappingWriteOutcome.DifferentTrackerKind(), StatusCodes.Status400BadRequest, "different-tracker-kind", "Different tracker kind",
                "Copy a mapping only from a connection to the same kind of tracker.");
            yield return CopyRefusal(new MappingWriteOutcome.AlreadyTheSame(), StatusCodes.Status409Conflict, "mapping-already-the-same", "Mapping already the same",
                "The mapping is already the same.");
        }

        private static TestCaseData CopyRefusal(MappingWriteOutcome outcome, int status, string code, string title, string detail)
            => new TestCaseData(outcome, status, code, title, detail).SetArgDisplayNames(outcome.GetType().Name);

        [TestCaseSource(nameof(CopyRefusals))]
        public async Task A_refused_copy_says_why_and_what_to_do(MappingWriteOutcome outcome, int status, string code, string title, string detail)
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.Copy(ConnectionId, 9, "t1", "s1", It.IsAny<IReadOnlyList<UnitId>>())).ReturnsAsync(outcome);

            var response = await Subject(administration).CopyMapping(ConnectionId, new MappingCopyRequest(9, "t1", "s1", []));

            var problem = response.TheProblem();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(((ObjectResult)response).StatusCode, Is.EqualTo(status));
                Assert.That(problem?.Extensions["code"], Is.EqualTo(code));
                Assert.That(problem?.Title, Is.EqualTo(title));
                Assert.That(problem?.Detail, Is.EqualTo(detail));
            }
        }

        [Test]
        public async Task A_copy_request_without_a_source_or_versions_or_units_hands_the_copy_zero_empty_text_and_no_units()
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.Copy(ConnectionId, 0, string.Empty, string.Empty, It.Is<IReadOnlyList<UnitId>>(units => units.Count == 0)))
                .ReturnsAsync(new MappingWriteOutcome.SameConnection());

            var response = await Subject(administration).CopyMapping(ConnectionId, new MappingCopyRequest(null, null, null, null));

            Assert.That(response.TheProblem()?.Extensions["code"], Is.EqualTo("same-connection"),
                "WHAT: a copy request without a source, versions or units was not asked as zero, empty text and no units.");
        }

        [Test]
        public async Task A_copy_whose_target_connection_is_missing_is_refused_naming_the_target()
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.Copy(ConnectionId, 9, "t", "s", It.IsAny<IReadOnlyList<UnitId>>())).ReturnsAsync(new MappingWriteOutcome.ConnectionNotFound());
            administration.Setup(each => each.Read(ConnectionId)).ReturnsAsync(new MappingRead.ConnectionNotFound());

            var response = await Subject(administration).CopyMapping(ConnectionId, new MappingCopyRequest(9, "t", "s", []));

            Assert.That(response.TheProblem()?.Detail, Does.StartWith("There is no connection 4,"));
        }

        [Test]
        public async Task A_copy_whose_source_connection_is_missing_is_refused_naming_the_source()
        {
            var administration = new Mock<IConnectionMappingAdministration>();
            administration.Setup(each => each.Copy(ConnectionId, 9, "t", "s", It.IsAny<IReadOnlyList<UnitId>>())).ReturnsAsync(new MappingWriteOutcome.ConnectionNotFound());
            administration.Setup(each => each.Read(ConnectionId)).ReturnsAsync(new MappingRead.Found(null!));

            var response = await Subject(administration).CopyMapping(ConnectionId, new MappingCopyRequest(9, "t", "s", []));

            Assert.That(response.TheProblem()?.Detail, Does.StartWith("There is no connection 9,"));
        }

        private static ConnectionMappingsController Subject(Mock<IConnectionMappingAdministration> administration)
            => new ConnectionMappingsController(administration.Object).AnsweringWithProblemDetails();
    }
}
