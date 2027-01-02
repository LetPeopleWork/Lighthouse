using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class ConnectionMappingChangeFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> SetStartingTypes(int connectionId, IReadOnlyList<StartingTypesInput> levels, [Service] IConnectionMappingAdministration mappings)
            => Answer(await mappings.SetStartingTypes(connectionId, [.. levels.Select(level => level.Entered())]), connectionId);

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> AddItemType(int connectionId, int level, string type, string version, [Service] IConnectionMappingAdministration mappings)
            => Answer(await mappings.Add(connectionId, LevelId.FromNumber(level), type, version), connectionId);

        /// <param name="confirmedUnits">The units the admin was shown as reading the type; the removal is refused when others read it by now.</param>
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public Task<SetUpPayload> RemoveItemType(
            int connectionId,
            int level,
            string type,
            string version,
            IReadOnlyList<UnitKey> confirmedUnits,
            [Service] IConnectionMappingAdministration mappings)
            => MappingRefusal.WhenOvertaken(async () => Answer(
                await mappings.Remove(connectionId, LevelId.FromNumber(level), type, version, [.. confirmedUnits.Select(unit => unit.ToUnitId())]),
                connectionId));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public Task<SetUpPayload> SaveLevelDefaults(
            int connectionId,
            int level,
            LevelDefaultsEditInput edit,
            [Service] ILevelDefaultsAdministration defaults,
            CancellationToken cancellationToken)
            => MappingRefusal.WhenOvertaken(async () => Answer(
                await defaults.Set(connectionId, LevelId.FromNumber(level), edit.Entered(), LevelDefaultsEdit.VersionNamed(edit.Version), edit.StartUpdates, cancellationToken),
                connectionId,
                level));

        private static SetUpPayload Answer(LevelDefaultsWriteOutcome outcome, int connectionId, int level) => outcome switch
        {
            LevelDefaultsWriteOutcome.Done => SetUpPayload.Done,
            LevelDefaultsWriteOutcome.ConnectionNotFound => SetUpPayload.Refused(MappingRefusal.NoSuchConnection(connectionId)),
            LevelDefaultsWriteOutcome.LevelNotFound => SetUpPayload.Refused(MappingRefusal.NoSuchLevel(level)),
            LevelDefaultsWriteOutcome.ChangedMeanwhile => SetUpPayload.Refused(MappingRefusal.ChangedMeanwhile),
            LevelDefaultsWriteOutcome.Refused refused => NotAccepted(refused.Message),
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };

        private static SetUpPayload Answer(MappingWriteOutcome outcome, int connectionId) => outcome switch
        {
            MappingWriteOutcome.Done => SetUpPayload.Done,
            MappingWriteOutcome.ConnectionNotFound => SetUpPayload.Refused(MappingRefusal.NoSuchConnection(connectionId)),
            MappingWriteOutcome.LevelNotFound { Level: { } missing } => SetUpPayload.Refused(MappingRefusal.NoSuchLevel(missing.ToNumber())),
            MappingWriteOutcome.ChangedMeanwhile => SetUpPayload.Refused(MappingRefusal.ChangedMeanwhile),
            MappingWriteOutcome.TypeMissing => NotAccepted(MappingSentences.TypeMissing),
            MappingWriteOutcome.AlreadyOnLevel already => NotAccepted(MappingSentences.AlreadyOnLevel(already.Type)),
            MappingWriteOutcome.NotOnLevel notOnLevel => NotAccepted(MappingSentences.NotOnLevel(notOnLevel.Type)),
            MappingWriteOutcome.ConnectorUsesNoItemTypes => NotAccepted(MappingSentences.ConnectorUsesNoItemTypes),
            MappingWriteOutcome.LevelNotFilledByConnector notFilled => NotAccepted(MappingSentences.LevelNotFilledByConnector(notFilled.Tracker, notFilled.HighestLevel)),
            // The others are about copying a mapping, which cannot be asked for here.
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };

        private static SetUpPayload NotAccepted(string sentence) => SetUpPayload.Refused(SetUpRefusal.NotAccepted(sentence));
    }
}
