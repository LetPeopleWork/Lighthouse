using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>The defaults one save sends, judged and held on the connection it is open for.</summary>
    internal sealed class DefaultsInASave(ConnectionSaveHandle save, ISentConnectionDefaults sent, IReadOnlyDictionary<int, AdditionalFieldDefinition> newFields)
    {
        /// <summary>Judged on the tracker alone, so it can be asked before the save changes anything.</summary>
        public ConnectionChangeOutcome? RefusalOfTheTracker()
        {
            List<ConnectionDefaultSetting> unsupported = [.. sent.Named().Where(setting => !SupportedConnectionDefaults.Honours(save.Connection.WorkTrackingSystem, setting))];
            List<string> unknown = [.. sent.NamedButNotHeld()];

            return unsupported.Count + unknown.Count == 0
                ? null
                : new ConnectionChangeOutcome.NotAccepted.DefaultsNotSupported(unsupported, unknown);
        }

        /// <summary>Judged once the save has changed the additional fields, because a default may name only a field that is left.</summary>
        public ConnectionChangeOutcome? RefusalOfTheConnection() => (ConnectionChangeOutcome?)ListThatCannotBeKept() ?? DefaultNamingNoField();

        public void Hold()
        {
            foreach (var fieldDefault in ConnectionFieldDefaults.All.Where(fieldDefault => sent.Sends(fieldDefault.Setting)))
            {
                Hold(fieldDefault);
            }
        }

        private void Hold(ConnectionFieldDefault fieldDefault)
        {
            if (fieldDefault.HoldParentSources is { } holdParentSources && ChoiceFor(fieldDefault) is { } choice)
            {
                holdParentSources(save.Connection, choice.Outcome?.List);
                return;
            }

            if (sent.BundleOf(fieldDefault.Setting) is { } bundle)
            {
                fieldDefault.HoldBundle?.Invoke(save.Connection, bundle);
            }

            var named = sent.FieldOf(fieldDefault.Setting);
            if (named is { } placeholder && newFields.TryGetValue(placeholder, out var addedInThisSave))
            {
                save.DefaultsAddedInThisSave[fieldDefault.Setting] = addedInThisSave;
                fieldDefault.PointAt(save.Connection, null);
                return;
            }

            fieldDefault.PointAt(save.Connection, named);
        }

        private ConnectionChangeOutcome.NotAccepted.ParentSourcesNotKept? ListThatCannotBeKept()
            => ConnectionFieldDefaults.All
                .Where(fieldDefault => ChoiceFor(fieldDefault)?.Outcome is { List: null })
                .Select(fieldDefault => new ConnectionChangeOutcome.NotAccepted.ParentSourcesNotKept(fieldDefault.HeldFor, ChoiceFor(fieldDefault)!.Outcome!.Violations))
                .FirstOrDefault();

        // Anything but a field of this connection, such as another connection's, would leave every unit that follows the
        // default reading a field that is not there.
        private ConnectionChangeOutcome.NotAccepted.DefaultNamesNoField? DefaultNamingNoField()
            => ConnectionFieldDefaults.All
                .Where(fieldDefault => !NamesOnlyFieldsOfTheConnection(fieldDefault))
                .Select(fieldDefault => new ConnectionChangeOutcome.NotAccepted.DefaultNamesNoField(fieldDefault.Setting))
                .FirstOrDefault();

        // A list names only fields that are stored: one added in this same save has no id yet, and is picked
        // for the list on the next save.
        private bool NamesOnlyFieldsOfTheConnection(ConnectionFieldDefault fieldDefault)
            => ChoiceFor(fieldDefault) is not null
                ? sent.FieldsOf(fieldDefault.Setting, HeldListOf(fieldDefault)).All(IsOrWasAField)
                : sent.FieldOf(fieldDefault.Setting) is not { } named || newFields.ContainsKey(named) || IsOrWasAField(named);

        // A field this same edit removes still counts, so that the save refuses the removal and says the default uses it.
        private bool IsOrWasAField(int field) => save.Connection.HoldsStoredField(field) || save.Removes(field);

        private ParentSourcesChoice? ChoiceFor(ConnectionFieldDefault fieldDefault)
            => sent.ParentSourcesChoiceFor(fieldDefault.Setting, HeldListOf(fieldDefault));

        private ParentSources? HeldListOf(ConnectionFieldDefault fieldDefault) => fieldDefault.ParentSourcesOn?.Invoke(save.Connection);
    }
}
