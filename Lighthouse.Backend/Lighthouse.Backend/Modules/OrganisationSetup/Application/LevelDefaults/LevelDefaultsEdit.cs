using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    /// <summary>What an admin sends for one level's defaults; a setting absent from <see cref="Sent"/> is left as stored.</summary>
    public sealed record LevelDefaultsEdit(IReadOnlyDictionary<SharedSetting, LevelDefaultValue> Sent)
    {
        /// <summary>
        /// Judges every sent setting on its own, so each independent reason reaches the admin in one answer, one per
        /// setting: first whether the level holds it at all, then whether the tracker can read it, then its value.
        /// </summary>
        public LevelDefaultsJudgement JudgedOn(LevelInEdit level)
        {
            ArgumentNullException.ThrowIfNull(level);
            List<LevelDefaultRefusal> refusals = [.. Sent.OrderBy(sent => sent.Key).Select(sent => RefusalOf(level, sent.Key, sent.Value)).OfType<LevelDefaultRefusal>()];
            if (refusals.Count > 0)
            {
                return new LevelDefaultsJudgement.Refused(refusals);
            }

            return new LevelDefaultsJudgement.Kept(Sent.Aggregate(level.Stored, (values, sent) => sent.Value.AppliedTo(sent.Key, values)));
        }

        private static LevelDefaultRefusal? RefusalOf(LevelInEdit level, SharedSetting setting, LevelDefaultValue value)
        {
            if (!level.PlaceOffers(setting))
            {
                return new LevelDefaultRefusal.NotOfferedOnLevel(setting, level.SaysItIsNotOffered(setting));
            }

            return level.TrackerHonours(setting)
                ? value.RefusalOn(level, setting)
                : new LevelDefaultRefusal.NotSupportedByTracker(setting, level.SaysTheTrackerCannotHoldIt(setting));
        }
    }
}
