using HotChocolate;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The refusals that the item types and the defaults of a level share.</summary>
    internal static class MappingRefusal
    {
        public static SetUpRefusal ChangedMeanwhile { get; } = new(SetUpRefusalReason.ChangedMeanwhile, MappingSentences.ChangedMeanwhile);

        public static SetUpRefusal NoSuchConnection(int connectionId) => SetUpRefusal.NotFound(MappingSentences.ConnectionNotFound(connectionId));

        public static SetUpRefusal NoSuchLevel(int level)
            => SetUpRefusal.NotFound($"{MappingSentences.LevelNotFound(level)} Read the levels and name one of them by the number in its level field.");

        /// <summary>Answers a save that someone else's save of the connection, its mapping or a unit overtook.</summary>
        public static Task<SetUpPayload> WhenOvertaken(Func<Task<SetUpPayload>> save)
            => OvertakenSave.AnsweredWith(() => SetUpPayload.Refused(ChangedMeanwhile), save);

        /// <summary>A read has no payload to refuse in, so it fails with the same sentence.</summary>
        public static GraphQLException AsError(this SetUpRefusal missing)
            => new(ErrorBuilder.New().SetMessage(missing.Message).SetCode(UnitRefusalCodes.NotFound).Build());
    }
}
