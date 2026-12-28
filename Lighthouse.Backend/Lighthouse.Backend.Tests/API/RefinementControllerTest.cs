using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class RefinementControllerTest
    {
        private const int UnitId = 12;

        private static readonly string[] WhatNoRowCarries = ["workItemAge", "stateCategory"];

        private readonly Mock<IUnitReader> units = new();

        private readonly Mock<IRefinementViewQuery> view = new();

        private RefinementController Subject() => new(units.Object, Mock.Of<IConnectionReader>(), view.Object, Mock.Of<ISizingLogQuery>());

        [Test]
        public void AUnitThatDoesNotExistIsNotFound()
        {
            var answer = Subject().GetRefinement(UnitId, null);

            Assert.That(answer.Result, Is.InstanceOf<NotFoundResult>());
        }

        // The tab shows name, parent and state only, so the answer does not send what nobody shows.
        [Test]
        public void NoRowCarriesAnAgeOrACategory()
        {
            var unit = new Team { Id = UnitId };
            var item = new WorkItem { ReferenceId = "GR-1", State = "Backlog", StateCategory = StateCategories.ToDo };
            units.Setup(reader => reader.FindTeam(UnitId)).Returns(unit);
            view.Setup(query => query.ForTeam(unit, null, null)).Returns(new RefinementView(
                true,
                [new RefinementRow(item, RowVotes.None, RowStanding.Ready)],
                Yardstick.None,
                VoterIdentityKind.SelfDeclared,
                RefinementNeed.Unavailable(NeedUnavailableReason.NoCadence)));

            var answer = (OkObjectResult)Subject().GetRefinement(UnitId, null).Result!;

            var sent = JsonSerializer.SerializeToElement((RefinementViewDto)answer.Value!, JsonSerializerOptions.Web);
            var carried = sent.GetProperty("workItems").EnumerateArray().Single().EnumerateObject().Select(property => property.Name);
            Assert.That(carried.Intersect(WhatNoRowCarries), Is.Empty);
        }
    }
}
