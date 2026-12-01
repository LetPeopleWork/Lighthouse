using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.Models
{
    public class TerminologyEntry : IEntity
    {
        [JsonRequired]
        public int Id { get; set; }

        public string Key { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string DefaultValue { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;

        /// <summary>
        /// Whether this word names a level, so it is changed by renaming the level rather than here. Answered on read
        /// only; a value sent back is ignored.
        /// </summary>
        [NotMapped]
#pragma warning disable S6964 // Only answered on read: a value a client sends back is never read, so an omitted one cannot change anything.
        public bool NamesALevel { get; init; }
#pragma warning restore S6964

        /// <summary>
        /// The Value that makes this entry render the given word: empty for its default word, because screens read
        /// an empty Value as "use the default word", and the word itself otherwise.
        /// </summary>
        public string ValueRendering(string word) => string.Equals(word, DefaultValue, StringComparison.Ordinal) ? string.Empty : word;
    }
}
