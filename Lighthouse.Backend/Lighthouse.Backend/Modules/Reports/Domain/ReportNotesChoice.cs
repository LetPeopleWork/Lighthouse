using System.Text.Json.Nodes;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>Whether a report's notes are printed in its PDF, and whether they say who wrote them.</summary>
    public enum ReportNotesChoice
    {
        None,
        WithNames,
        WithoutNames,
    }

    /// <summary>The words a report's row holds for the choice. Other versions read the same row, so a word never changes.</summary>
    public static class ReportNotesChoiceWords
    {
        /// <summary>The choice a row holds. A word or shape a later version stored, or nothing at all, asks for no notes.</summary>
        public static ReportNotesChoice Read(JsonNode? stored)
            => stored is JsonValue value && value.TryGetValue(out string? text)
                ? Array.Find(Enum.GetValues<ReportNotesChoice>(), choice => WordOf(choice) == text)
                : ReportNotesChoice.None;

        public static JsonNode Stored(this ReportNotesChoice choice)
            => JsonValue.Create(WordOf(choice));

#pragma warning disable CS8524 // Every named choice has an arm, so a new one fails the build; an int cast outside the enum is not a choice.
        private static string WordOf(ReportNotesChoice choice) => choice switch
        {
            ReportNotesChoice.None => "none",
            ReportNotesChoice.WithNames => "with-names",
            ReportNotesChoice.WithoutNames => "without-names",
        };
#pragma warning restore CS8524
    }
}
