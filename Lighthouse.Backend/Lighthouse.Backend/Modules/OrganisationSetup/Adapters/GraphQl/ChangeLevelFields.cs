using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class ChangeLevelFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> AddLevel(string unitSingular, string unitPlural, string itemSingular, string itemPlural, [Service] LevelChanges levels, CancellationToken cancellationToken)
        {
            var outcome = await levels.Add(new LevelNames(unitSingular, unitPlural, itemSingular, itemPlural), cancellationToken);
            return outcome switch
            {
                LevelWriteOutcome.Added => SetUpPayload.Done,
                LevelWriteOutcome.NotBuilt => throw new GraphQLException(LevelFields.NotBuilt),
                LevelWriteOutcome.NothingToAddAbove => SetUpPayload.Refused(SetUpRefusal.NotFound("A level is added above the level where the work is done.")),
                LevelWriteOutcome.LevelAboveExists existing => SetUpPayload.Refused(SetUpRefusal.NotAccepted(LevelSentences.LevelAboveExists(existing.LeafUnitPlural))),
                LevelWriteOutcome.NameMissing missing => SetUpPayload.Refused(SetUpRefusal.NotAccepted(LevelSentences.NamesMissing(missing.Fields, "add the level"))),
                LevelWriteOutcome.NeedsPremium => SetUpPayload.Refused(new SetUpRefusal(SetUpRefusalReason.NotPremium, LevelSentences.ThirdLevelNeedsPremium)),
                LevelWriteOutcome.ChangedMeanwhile => SetUpPayload.Refused(SetUpRefusal.NotAccepted(LevelSentences.ChangedMeanwhile)),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> RenameLevel(int level, string unitSingular, string unitPlural, string itemSingular, string itemPlural, [Service] LevelRenaming renaming)
        {
            var outcome = await renaming.Rename(LevelId.FromNumber(level), new LevelNames(unitSingular, unitPlural, itemSingular, itemPlural));
            return outcome switch
            {
                LevelWriteOutcome.Done => SetUpPayload.Done,
                LevelWriteOutcome.NeedsPremium => SetUpPayload.Refused(SetUpRefusal.NotPremium),
                LevelWriteOutcome.NameMissing missing => SetUpPayload.Refused(SetUpRefusal.NotAccepted(LevelSentences.NamesMissing(missing.Fields, "save the rename"))),
                LevelWriteOutcome.NotFound => SetUpPayload.Refused(SetUpRefusal.NotFound("Read the levels again and rename one of the levels it answers, by the number in its level field.")),
                LevelWriteOutcome.ChangedMeanwhile => SetUpPayload.Refused(SetUpRefusal.NotAccepted(LevelSentences.RenameChangedMeanwhile)),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> RemoveLevel(int level, [Service] LevelChanges levels, CancellationToken cancellationToken)
        {
            var outcome = await levels.Remove(LevelId.FromNumber(level), cancellationToken);
            return outcome switch
            {
                LevelWriteOutcome.Done => SetUpPayload.Done,
                LevelWriteOutcome.NotBuilt => throw new GraphQLException(LevelFields.NotBuilt),
                LevelWriteOutcome.LeafLevelStays => SetUpPayload.Refused(SetUpRefusal.NotAccepted(LevelSentences.LeafLevelStays)),
                LevelWriteOutcome.NotTheTopLevel => SetUpPayload.Refused(SetUpRefusal.NotFound(LevelSentences.NotTheTopLevel(level))),
                LevelWriteOutcome.NothingToRemoveAbove nothing => SetUpPayload.Refused(SetUpRefusal.NotFound(LevelSentences.NothingToRemoveAbove(nothing.LeafUnitPlural))),
                LevelWriteOutcome.StillHoldsUnits holding => SetUpPayload.Refused(new SetUpRefusal(SetUpRefusalReason.LevelHoldsUnits, LevelSentences.StillHoldsUnits(holding))),
                LevelWriteOutcome.ChangedMeanwhile => SetUpPayload.Refused(SetUpRefusal.NotAccepted(LevelSentences.ChangedMeanwhile)),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }
    }
}
