using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// One level's shared defaults. A setting the level does not hold is left out of the JSON; one it holds but that
    /// is not set is written as null. Read back, a member that was sent is held, so a sent null clears the setting.
    /// </summary>
    [JsonConverter(typeof(LevelDefaultsDtoConverter))]
    public sealed record LevelDefaultsDto(
        IReadOnlyList<ParentSourceEntryDto>? ParentSources,
        EstimationDefaultDto? Estimation,
        int? DependencyField,
        int? SizeEstimateField,
        int? FeatureOwnerField)
    {
        /// <summary>The settings this carries; any other member is left out of the JSON.</summary>
        [JsonIgnore]
        public IReadOnlySet<SharedSetting> Held { get; init; } = new HashSet<SharedSetting>();

        public static LevelDefaultsDto From(LevelDefaultsOnLevel level)
        {
            ArgumentNullException.ThrowIfNull(level);
            var values = level.Values;
            return new LevelDefaultsDto(
                values.ParentSources is { } list ? [.. ParentSourceEntryDto.ListOf(list).OfType<ParentSourceEntryDto>()] : null,
                EstimationDefaultDto.From(values.Estimation),
                values.DependencyFieldId,
                values.SizeEstimateFieldId,
                values.FeatureOwnerFieldId)
            {
                Held = level.Offered,
            };
        }

        /// <summary>The edit these members send; an entry naming nothing is kept so that the list refuses it.</summary>
        public LevelDefaultsEdit ToEdit()
            => new(Held.ToDictionary(setting => setting, ValueOf));

#pragma warning disable CS8524 // Every named setting has an arm; an int cast outside the enum is not a setting.
        private LevelDefaultValue ValueOf(SharedSetting setting) => setting switch
        {
            SharedSetting.ParentSources => new LevelDefaultValue.OfParentSources([.. (ParentSources ?? [ParentSourceEntryDtoForTheOwnParent]).Select(entry => entry.ToEntry()!)]),
            SharedSetting.Estimation => new LevelDefaultValue.OfEstimation(Estimation?.ToBundle() ?? Models.EstimationBundle.None),
            SharedSetting.DependencyField => new LevelDefaultValue.OfField(DependencyField),
            SharedSetting.SizeEstimateField => new LevelDefaultValue.OfField(SizeEstimateField),
            SharedSetting.FeatureOwnerField => new LevelDefaultValue.OfField(FeatureOwnerField),
        };
#pragma warning restore CS8524

        // A sent null list asks for no list of the level's own, which reads the tracker's own parent.
        private static readonly ParentSourceEntryDto ParentSourceEntryDtoForTheOwnParent = new() { Kind = Models.ParentSourceKind.TrackerParent };

        /// <summary>The JSON name of each setting's member.</summary>
        internal static readonly IReadOnlyDictionary<SharedSetting, string> MemberNames = new Dictionary<SharedSetting, string>
        {
            [SharedSetting.ParentSources] = "parentSources",
            [SharedSetting.Estimation] = "estimation",
            [SharedSetting.DependencyField] = "dependencyField",
            [SharedSetting.SizeEstimateField] = "sizeEstimateField",
            [SharedSetting.FeatureOwnerField] = "featureOwnerField",
        };
    }

    /// <summary>Writes only the members a level holds, and reads which members were sent.</summary>
    internal sealed class LevelDefaultsDtoConverter : JsonConverter<LevelDefaultsDto>
    {
        public override LevelDefaultsDto Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return ReadFrom(document.RootElement, options);
        }

        public override void Write(Utf8JsonWriter writer, LevelDefaultsDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            WriteMembers(writer, value, options);
            writer.WriteEndObject();
        }

        internal static void WriteMembers(Utf8JsonWriter writer, LevelDefaultsDto value, JsonSerializerOptions options)
        {
            foreach (var (setting, name) in LevelDefaultsDto.MemberNames.Where(member => value.Held.Contains(member.Key)))
            {
                writer.WritePropertyName(name);
                JsonSerializer.Serialize(writer, MemberOf(value, setting), options);
            }
        }

        /// <summary>The defaults members of an object, each one held when it is there, whatever else the object carries.</summary>
        internal static LevelDefaultsDto ReadFrom(JsonElement element, JsonSerializerOptions options)
        {
            var sent = LevelDefaultsDto.MemberNames
                .Where(member => TryMember(element, member.Value, out _))
                .Select(member => member.Key)
                .ToHashSet();
            return new LevelDefaultsDto(
                MemberAs<List<ParentSourceEntryDto>>(element, SharedSetting.ParentSources, options),
                MemberAs<EstimationDefaultDto>(element, SharedSetting.Estimation, options),
                MemberAs<int?>(element, SharedSetting.DependencyField, options),
                MemberAs<int?>(element, SharedSetting.SizeEstimateField, options),
                MemberAs<int?>(element, SharedSetting.FeatureOwnerField, options))
            {
                Held = sent,
            };
        }

        private static T? MemberAs<T>(JsonElement element, SharedSetting setting, JsonSerializerOptions options)
            => TryMember(element, LevelDefaultsDto.MemberNames[setting], out var member) ? member.Deserialize<T>(options) : default;

        // Names are matched without regard to case, as the rest of the API reads its bodies.
        private static bool TryMember(JsonElement element, string name, out JsonElement member)
        {
            var found = element.EnumerateObject().Where(property => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)).Select(property => (JsonElement?)property.Value).FirstOrDefault();
            member = found ?? default;
            return found is not null;
        }

#pragma warning disable CS8524 // Every named setting has an arm; an int cast outside the enum is not a setting.
        private static object? MemberOf(LevelDefaultsDto value, SharedSetting setting) => setting switch
        {
            SharedSetting.ParentSources => value.ParentSources,
            SharedSetting.Estimation => value.Estimation,
            SharedSetting.DependencyField => value.DependencyField,
            SharedSetting.SizeEstimateField => value.SizeEstimateField,
            SharedSetting.FeatureOwnerField => value.FeatureOwnerField,
        };
#pragma warning restore CS8524
    }
}
