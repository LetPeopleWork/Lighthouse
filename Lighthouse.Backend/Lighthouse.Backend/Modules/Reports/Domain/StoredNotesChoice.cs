using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// The one member of a stored payload that belongs to every report, whatever its type: whether its PDF prints the notes.
    /// No type of report reads or writes it.
    /// </summary>
    public static class StoredNotesChoice
    {
        private const string Member = "notesInPdf";

        public static ReportNotesChoice Read(string payloadJson)
            => ReportNotesChoiceWords.Read(JsonSerializer.Deserialize<PayloadOfAnyType>(payloadJson, ThenAndNowPayload.JsonOptions)?.NotesInPdf);

        /// <summary>The payload with the choice in it. Without a choice it stays as it is, also where a later version stored a word this one does not know.</summary>
        public static string Written(string payloadJson, ReportNotesChoice? choice)
        {
            if (choice is not { } chosen)
            {
                return payloadJson;
            }

            var payload = JsonNode.Parse(payloadJson) as JsonObject ?? throw new JsonException("A report's payload is no JSON object, so it cannot hold the choice about notes");
            payload[Member] = chosen.Stored();
            return payload.ToJsonString();
        }

        private sealed record PayloadOfAnyType(JsonNode? NotesInPdf);
    }
}
