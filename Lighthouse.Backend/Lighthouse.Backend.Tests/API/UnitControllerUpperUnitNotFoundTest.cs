using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// A number nobody holds on an upper level is not found before the upper unit's own checks run, on the level right
    /// above the leaf units as on every level above it, so a bad body for a missing unit never answers otherwise.
    /// </summary>
    [TestFixture]
    public class UnitControllerUpperUnitNotFoundTest
    {
        private const int NobodysNumber = 99;

        private static readonly string[] Operations = ["read", "settings", "save"];

        [Test]
        public async Task An_upper_unit_nobody_holds_is_not_found_on_every_level_above_the_leaf_units(
            [Values(2, 3, 10)] int level, [ValueSource(nameof(Operations))] string operation)
        {
            // No endpoints are given: an upper unit's checks that ran before the existence check would fail on them.
            var subject = new UnitController(null!, null!, Mock.Of<IUnitReader>(), new SettingBodies(Options.Create(new JsonOptions())),
                Mock.Of<IFeatureListService>(), null!);

            var answer = await (operation switch
            {
                "read" => subject.Get(level, NobodysNumber),
                "settings" => subject.Settings(level, NobodysNumber),
                _ => subject.Save(level, NobodysNumber, JsonElement.Parse("{}")),
            });

            Assert.That(answer, Is.InstanceOf<NotFoundResult>(),
                $"WHAT: {operation} of upper unit {NobodysNumber} on level {level} answered {answer.GetType().Name}. WHY: every upper level answers a missing unit "
                + "the same, first, before the unit's own checks. HOW: check that the unit exists on its level before answering, for every upper level.");
        }
    }
}
