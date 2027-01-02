using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    using LevelDefaults = Lighthouse.Backend.Models.LevelDefaults;

    /// <summary>The value an admin sends for one shared setting of a level, in the shape that setting holds.</summary>
    public abstract record LevelDefaultValue
    {
        private LevelDefaultValue()
        {
        }

        /// <summary>The list an edit sends; sending none asks for no list of the level's own, which reads the tracker's own parent.</summary>
        /// <param name="entries">An entry naming nothing is kept as null, so that the list refuses it.</param>
        public static LevelDefaultValue ParentSourcesSent(IEnumerable<ParentSourceEntry?>? entries)
            => new OfParentSources([.. (entries ?? [ParentSourceEntry.TrackerParent]).Select(entry => entry!)]);

        /// <summary>The estimation an edit sends; sending none clears it.</summary>
        public static LevelDefaultValue EstimationSent(EstimationBundle? bundle) => new OfEstimation(bundle ?? EstimationBundle.None);

        /// <summary>What the stored defaults hold for the setting, in the shape an edit sends it.</summary>
#pragma warning disable CS8524 // Every named setting has an arm; an int cast outside the enum is not a setting.
        public static LevelDefaultValue StoredIn(SharedSetting setting, LevelDefaults stored)
        {
            ArgumentNullException.ThrowIfNull(stored);
            return setting switch
            {
                SharedSetting.ParentSources => new OfParentSources(stored.ParentSources?.Entries ?? []),
                SharedSetting.Estimation => new OfEstimation(stored.Estimation),
                SharedSetting.DependencyField => new OfField(stored.DependencyFieldId),
                SharedSetting.SizeEstimateField => new OfField(stored.SizeEstimateFieldId),
                SharedSetting.FeatureOwnerField => new OfField(stored.FeatureOwnerFieldId),
            };
        }
#pragma warning restore CS8524

        /// <summary>The Additional Fields this value names.</summary>
        public abstract IReadOnlyList<int> FieldIds();

        /// <summary>Why the value cannot be held on the level, or null when it can; only the value's own shape and fields are judged here.</summary>
        public LevelDefaultRefusal? RefusalOn(LevelInEdit level, SharedSetting setting)
        {
            ArgumentNullException.ThrowIfNull(level);
            return ShapeRefusalOn(level, setting)
                ?? (FieldIds().All(level.HoldsField) ? null : new LevelDefaultRefusal.NamesNoFieldOfConnection(setting, level.SaysItNamesNoField(setting)));
        }

        /// <summary>The defaults once this value is held for the setting; a value is only applied after <see cref="RefusalOn"/> found nothing.</summary>
        public abstract LevelDefaults AppliedTo(SharedSetting setting, LevelDefaults values);

        private protected virtual LevelDefaultRefusal? ShapeRefusalOn(LevelInEdit level, SharedSetting setting) => null;

        private static InvalidOperationException NotItsShape(SharedSetting setting, LevelDefaultValue value)
            => new($"The {setting} setting cannot hold {value}; the edit was built with a value of another setting's shape.");

        public sealed record OfParentSources(IReadOnlyList<ParentSourceEntry> Entries) : LevelDefaultValue
        {
            public override IReadOnlyList<int> FieldIds() => [.. Entries.Select(entry => entry.AdditionalFieldDefinitionId).OfType<int>()];

            public override LevelDefaults AppliedTo(SharedSetting setting, LevelDefaults values)
                => setting == SharedSetting.ParentSources
                    ? values with { ParentSources = ParentSources.Of(Entries).List }
                    : throw NotItsShape(setting, this);

            private protected override LevelDefaultRefusal? ShapeRefusalOn(LevelInEdit level, SharedSetting setting)
                => ParentSources.Of(Entries) is { List: null } refused
                    ? new LevelDefaultRefusal.ParentSourcesCannotBeKept(setting, level.SaysTheListCannotBeKept(setting, refused))
                    : null;
        }

        public sealed record OfEstimation(EstimationBundle Bundle) : LevelDefaultValue
        {
            public override IReadOnlyList<int> FieldIds() => Bundle.AdditionalFieldDefinitionId is { } field ? [field] : [];

            public override LevelDefaults AppliedTo(SharedSetting setting, LevelDefaults values)
                => setting == SharedSetting.Estimation ? values with { Estimation = Bundle } : throw NotItsShape(setting, this);
        }

        public sealed record OfField(int? AdditionalFieldDefinitionId) : LevelDefaultValue
        {
            public override IReadOnlyList<int> FieldIds() => AdditionalFieldDefinitionId is { } field ? [field] : [];

            public override LevelDefaults AppliedTo(SharedSetting setting, LevelDefaults values) => setting switch
            {
                SharedSetting.DependencyField => values with { DependencyFieldId = AdditionalFieldDefinitionId },
                SharedSetting.SizeEstimateField => values with { SizeEstimateFieldId = AdditionalFieldDefinitionId },
                SharedSetting.FeatureOwnerField => values with { FeatureOwnerFieldId = AdditionalFieldDefinitionId },
                _ => throw NotItsShape(setting, this),
            };
        }
    }
}
