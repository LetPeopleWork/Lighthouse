using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>The texts <see cref="StateMappings.Taking"/> refuses a body with, for the tests that pin each rule's wording.</summary>
    public static class StateMappingsTaking
    {
        /// <summary>Only the rules that read the mappings themselves: the lists and wait states of the save are empty, and no unit is stored.</summary>
        public static StateMappingsAnswer OfMappings(List<StateMapping> mappings)
            => Of(mappings, new StateCategoryLists([], [], [], mappings), [], held: null);

        /// <summary>The save as the controllers hand it to the value: the mappings, lists and wait states it sends, judged against the stored unit when there is one.</summary>
        public static StateMappingsAnswer OfSettings(SettingsOwnerDtoBase settings, WorkTrackingSystemOptionsOwner? held = null)
            => Of(settings.StateMappingsAsSent(), settings.CategoryListsAsSent(), settings.WaitStates ?? [], held);

        private static StateMappingsAnswer Of(List<StateMapping> sent, StateCategoryLists lists, List<string> waitStates, WorkTrackingSystemOptionsOwner? held)
        {
            try
            {
                StateMappings.Taking(sent, lists, waitStates, held);
                return new StateMappingsAnswer([]);
            }
            catch (InvalidValuesException refusal)
            {
                return new StateMappingsAnswer([.. refusal.Texts]);
            }
        }

        public sealed record StateMappingsAnswer(List<string> Errors)
        {
            public bool IsValid => Errors.Count == 0;
        }
    }
}
