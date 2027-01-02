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
            => Answer(await mappings.SetStartingTypes(connectionId, [.. levels.Select(level => level.Entered())]));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> AddItemType(int connectionId, int level, string type, string version, [Service] IConnectionMappingAdministration mappings)
            => Answer(await mappings.Add(connectionId, LevelId.FromNumber(level), type, version));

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
                await mappings.Remove(connectionId, LevelId.FromNumber(level), type, version, [.. confirmedUnits.Select(unit => unit.ToUnitId())])));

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

        /// <param name="targetVersion">The version of the target's mapping the preview answered.</param>
        /// <param name="sourceVersion">The version of the source's mapping the preview answered.</param>
        /// <param name="confirmedUnits">The units the preview said stop reading a type; the copy is refused when they differ by now.</param>
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public Task<SetUpPayload> CopyMapping(
            int connectionId,
            int from,
            string targetVersion,
            string sourceVersion,
            IReadOnlyList<UnitKey> confirmedUnits,
            [Service] IConnectionMappingAdministration mappings)
            => MappingRefusal.WhenOvertaken(async () => Answer(
                await mappings.Copy(connectionId, from, targetVersion, sourceVersion, [.. confirmedUnits.Select(unit => unit.ToUnitId())])));

        private static SetUpPayload Answer(LevelDefaultsWriteOutcome outcome, int connectionId, int level) => outcome switch
        {
            LevelDefaultsWriteOutcome.Done => SetUpPayload.Done,
            LevelDefaultsWriteOutcome.ConnectionNotFound => SetUpPayload.Refused(MappingRefusal.NoSuchConnection(connectionId)),
            LevelDefaultsWriteOutcome.LevelNotFound => SetUpPayload.Refused(MappingRefusal.NoSuchLevel(level)),
            LevelDefaultsWriteOutcome.ChangedMeanwhile => SetUpPayload.Refused(MappingRefusal.ChangedMeanwhile),
            LevelDefaultsWriteOutcome.Refused refused => NotAccepted(refused.Message),
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };

        private static SetUpPayload Answer(MappingWriteOutcome outcome) => outcome switch
        {
            MappingWriteOutcome.Done => SetUpPayload.Done,
            MappingWriteOutcome.ConnectionNotFound missing => SetUpPayload.Refused(MappingRefusal.NoSuchConnection(missing.ConnectionId)),
            MappingWriteOutcome.LevelNotFound { Level: { } missing } => SetUpPayload.Refused(MappingRefusal.NoSuchLevel(missing.ToNumber())),
            MappingWriteOutcome.ChangedMeanwhile => SetUpPayload.Refused(MappingRefusal.ChangedMeanwhile),
            MappingWriteOutcome.TypeMissing => NotAccepted(MappingSentences.TypeMissing),
            MappingWriteOutcome.AlreadyOnLevel already => NotAccepted(MappingSentences.AlreadyOnLevel(already.Type)),
            MappingWriteOutcome.NotOnLevel notOnLevel => NotAccepted(MappingSentences.NotOnLevel(notOnLevel.Type)),
            MappingWriteOutcome.ConnectorUsesNoItemTypes => NotAccepted(MappingSentences.ConnectorUsesNoItemTypes),
            MappingWriteOutcome.LevelNotFilledByConnector notFilled => NotAccepted(MappingSentences.LevelNotFilledByConnector(notFilled.Tracker, notFilled.HighestLevel)),
            MappingWriteOutcome.SameConnection => NotAccepted(MappingSentences.SameConnection),
            MappingWriteOutcome.DifferentTrackerKind => NotAccepted(MappingSentences.DifferentTrackerKind),
            MappingWriteOutcome.AlreadyTheSame => NotAccepted(MappingSentences.AlreadyTheSame),
            _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
        };

        private static SetUpPayload NotAccepted(string sentence) => SetUpPayload.Refused(SetUpRefusal.NotAccepted(sentence));
    }
}
