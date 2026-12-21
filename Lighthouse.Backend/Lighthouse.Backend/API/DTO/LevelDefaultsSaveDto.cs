using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>An admin's edit of one level's defaults; a member left out is kept as stored, a member sent as null is cleared.</summary>
    /// <param name="Version">The defaults version the edit was made on, so an edit of defaults changed meanwhile is refused.</param>
    [JsonConverter(typeof(LevelDefaultsSaveDtoConverter))]
    public sealed record LevelDefaultsSaveDto(
        IReadOnlyList<ParentSourceEntryDto>? ParentSources,
        EstimationDefaultDto? Estimation,
        int? DependencyField,
        int? SizeEstimateField,
        int? FeatureOwnerField,
        string? Version,
        bool? StartUpdates)
    {
        [JsonIgnore]
        internal LevelDefaultsDto Sent { get; init; } = new(null, null, null, null, null);

        public LevelDefaultsEdit ToEdit() => Sent.ToEdit();

        /// <summary>The version as the defaults hold it; a version that is no version can only be outdated.</summary>
        public Guid? VersionSent()
        {
            if (Version is null)
            {
                return null;
            }

            return Guid.TryParse(Version, out var parsed) ? parsed : Guid.NewGuid();
        }
    }

    /// <summary>Reads which defaults members were sent, so a member left out is told apart from one sent as null.</summary>
    internal sealed class LevelDefaultsSaveDtoConverter : JsonConverter<LevelDefaultsSaveDto>
    {
        public override LevelDefaultsSaveDto Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var sent = LevelDefaultsDtoConverter.ReadFrom(root, options);
            return new LevelDefaultsSaveDto(
                sent.ParentSources,
                sent.Estimation,
                sent.DependencyField,
                sent.SizeEstimateField,
                sent.FeatureOwnerField,
                Member(root, "version") is { ValueKind: JsonValueKind.String } version ? version.GetString() : null,
                Member(root, "startUpdates") is { ValueKind: JsonValueKind.True })
            {
                Sent = sent,
            };
        }

        public override void Write(Utf8JsonWriter writer, LevelDefaultsSaveDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            LevelDefaultsDtoConverter.WriteMembers(writer, value.Sent, options);
            writer.WriteString("version", value.Version);
            writer.WriteBoolean("startUpdates", value.StartUpdates ?? false);
            writer.WriteEndObject();
        }

        private static JsonElement? Member(JsonElement element, string name)
            => element.EnumerateObject().Where(property => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)).Select(property => (JsonElement?)property.Value).FirstOrDefault();
    }
}
