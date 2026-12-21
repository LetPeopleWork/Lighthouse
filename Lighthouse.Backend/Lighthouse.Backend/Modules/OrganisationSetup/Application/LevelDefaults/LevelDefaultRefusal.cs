using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    /// <summary>Why one setting of a level-defaults edit cannot be stored, with the message the admin reads.</summary>
    public abstract record LevelDefaultRefusal(SharedSetting Setting, string Message)
    {
        public sealed record NotOfferedOnLevel(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message);

        public sealed record NotSupportedByTracker(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message);

        public sealed record NamesNoFieldOfConnection(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message);

        public sealed record ParentSourcesCannotBeKept(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message);
    }
}
