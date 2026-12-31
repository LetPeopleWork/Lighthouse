using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models.Auth;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    [TestFixture]
    public class OpenApiExactDocumentTest
    {
        private const string ApiKeyCreationPath = "/api/v1/apikeys";
        private const string VersionUpdateCheckPath = "/api/v1/Version/hasupdate";

        // What the application sent for a client asking for plain text before the document set-up changed.
        private const string ContentTypeSentForPlainTextRequestRecordedBeforeTheChange = "application/json; charset=utf-8";

        private static readonly string[] ApplicationJsonConverters = ["JsonStringEnumConverter", "UtcDateTimeConverter"];

        private static readonly string[] MarksOfTheOldFieldsAndTheirReplacements =
        [
            "UserAuthorizationSummary.adminTeamIds: deprecated", "UserAuthorizationSummary.adminPortfolioIds: deprecated", "UserAuthorizationSummary.adminUnits: current",
            "ReportSummary.ownerKind: deprecated", "ReportSummary.ownerLevel: current", "ReportRead.ownerKind: deprecated", "ReportRead.ownerLevel: current",
        ];

        private OpenApiDocumentFixture fixture = null!;

        [OneTimeSetUp]
        public void BuildTheDocumentOnce()
        {
            fixture = OpenApiDocumentFixture.Build();
        }

        [Test]
        public void A_time_per_state_candidate_carries_no_parent()
        {
            var properties = fixture.PropertyNamesOf("CumulativeStateTimeCandidateRowDto");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(properties, Does.Contain("referenceId"));
                Assert.That(properties, Does.Not.Contain("parentReferenceId"));
            }
        }

        [TestCase("/api/v1/teams/{teamId}/metrics/flowEfficiencyInfo")]
        [TestCase("/api/v1/portfolios/{portfolioId}/metrics/flowEfficiencyInfo")]
        public void Flow_efficiency_takes_no_selection_of_items(string path)
        {
            var parameters = fixture.ParameterNamesOf(path, "get");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameters, Does.Contain("startDate"));
                Assert.That(parameters, Does.Not.Contain("itemIds"));
            }
        }

        [Test]
        public void Document_lists_every_property_a_feature_answer_always_writes_as_required()
        {
            // Read off FeatureDto and WorkItemDto: every public property except IsStale and StaleReasons,
            // which are left off the wire when null.
            string[] expected =
            [
                "approximate", "blockedSince", "blockingPortfolios", "canMove", "closedDate", "currentStateEnteredAt",
                "closedDay", "currentStateEnteredDay", "cycleTime", "dependsOn", "estimate", "forecasts", "hasNoChildWorkItemsYet", "id", "isBlocked",
                "isUsingDefaultFeatureSize", "lastUpdated", "level", "moveBlockReason", "name", "namedCycleTimes", "owningTeam",
                "parentWorkItemReference", "position", "projects", "referenceId", "remainingWork", "size", "startForecast",
                "startedDate", "startedDay", "state", "stateCategory", "teamForecasts", "teamsWithoutForecast", "totalWork", "type", "url",
                "workItemAge", "outlookReasons", "progressDone", "progressTotal", "unitsBelow"
            ];

            var actual = fixture.RequiredPropertiesOf(nameof(FeatureDto));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(actual, Is.EquivalentTo(expected),
                    "WHAT: the document's required list for a feature differs from the properties the answer always writes. WHY: a generated client treats an always-present value as optional. HOW: mark every property without JsonIgnore of a response type required.");
            }
        }

        [Test]
        public void Document_lets_a_feature_estimate_and_a_delivery_source_reason_be_null()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(fixture.PropertyAcceptsNull(nameof(FeatureDto), "estimate"), Is.True,
                    "WHAT: FeatureDto.estimate is not an allOf over its type marked nullable. WHY: a feature without an estimate answers null. HOW: use allOf to extend reference schemas so nullable can sit beside the reference.");
                Assert.That(fixture.PropertyAcceptsNull(nameof(DeliveryWithLikelihoodDto), "sourceUnavailableReason"), Is.True,
                    "WHAT: DeliveryWithLikelihoodDto.sourceUnavailableReason is not an allOf over its enum marked nullable. WHY: a delivery with a reachable source answers null. HOW: same set-up as for estimate.");
            }
        }

        [Test]
        public void Document_marks_the_old_admin_lists_and_report_owner_kind_deprecated_beside_their_unit_replacements()
        {
            (string Schema, string Property)[] properties =
            [
                ("UserAuthorizationSummary", "adminTeamIds"), ("UserAuthorizationSummary", "adminPortfolioIds"), ("UserAuthorizationSummary", "adminUnits"),
                ("ReportSummary", "ownerKind"), ("ReportSummary", "ownerLevel"), ("ReportRead", "ownerKind"), ("ReportRead", "ownerLevel"),
            ];

            var marks = properties.Select(property => $"{property.Schema}.{property.Property}: {MarkOf(property.Schema, property.Property)}");

            Assert.That(marks, Is.EqualTo(MarksOfTheOldFieldsAndTheirReplacements), "WHAT: the document does not mark the old admin lists and the report owner kind deprecated, or lacks the admin units or the owner level. WHY: a client generated from the document must learn which fields go away and which replace them, since a Team or Portfolio word cannot name a unit above level 2. HOW: mark the old members [Obsolete], have the document carry deprecated for them, and describe adminUnits and ownerLevel.");
        }

        private string MarkOf(string schema, string property)
        {
            var described = fixture.Schema(schema)?["properties"]?[property];
            if (described is null)
            {
                return "absent";
            }

            return described["deprecated"]?.GetValue<bool>() == true ? "deprecated" : "current";
        }

        [Test]
        public void Document_does_not_let_a_feature_name_be_null()
        {
            Assert.That(fixture.PropertyIsMarkedNullable(nameof(FeatureDto), "name"), Is.False,
                "WHAT: FeatureDto.name is marked nullable. WHY: the name is a non-nullable string, so a client must rely on it. HOW: read the nullable annotations of the response types.");
        }

        [Test]
        public void Document_lists_only_json_for_answers_and_keeps_the_text_types_a_request_accepts()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(fixture.AnswerMediaTypes(), Does.Contain("application/json"),
                    "The document must list answers at all, or the next check proves nothing.");
                Assert.That(fixture.AnswerMediaTypesThatAreText(), Is.Empty,
                    "WHAT: an answer lists a text media type. WHY: the server answers JSON. HOW: remove text/plain and text/json from response content only.");
                Assert.That(fixture.RequestMediaTypesOf(ApiKeyCreationPath, "post"), Does.Contain("text/json"),
                    "WHAT: a request body lost a media type it accepts. WHY: only answers are trimmed. HOW: leave request body content alone.");
            }
        }

        [Test]
        public void Document_gives_the_update_check_a_boolean_body()
        {
            Assert.That(fixture.AnswerSchemaTypeOf(VersionUpdateCheckPath, "get"), Is.EqualTo("boolean"),
                "WHAT: GET Version/hasupdate has no boolean answer schema. WHY: a generated client gets no type for the answer. HOW: declare the action's return type as ActionResult of bool.");
        }

        [Test]
        public void Document_keeps_the_properties_of_a_request_only_body_optional()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(fixture.Schema(nameof(CreateApiKeyRequest)), Is.Not.Null, "The request body must be described.");
                Assert.That(fixture.RequiredPropertiesOf(nameof(CreateApiKeyRequest)), Is.Empty,
                    "WHAT: a request-only body lists required properties. WHY: required is decided by what an answer always writes, and this type is never an answer. HOW: visit response types only.");
                Assert.That(fixture.RequiredPropertiesOf(nameof(ApiKeyScopeDto)), Is.Empty,
                    "WHAT: the scope entry of the key request lists required properties. WHY: a client older than the entry's level sends none, and a required level refuses its request. HOW: keep the answer's scope entry in its own type, ApiKeyScopeInfo, so the request's entry is never an answer.");
                Assert.That(fixture.RequiredPropertiesOf(nameof(ApiKeyScopeInfo)), Does.Contain("level"),
                    "WHAT: the scope entry of the key answer does not list level as required. WHY: the answer always writes it. HOW: answer the key's scopes as ApiKeyScopeInfo.");
            }
        }

        [Test]
        public void Server_keeps_the_formatters_it_had_so_what_it_sends_does_not_change()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(fixture.OutputFormatterTypes(), Is.EqualTo(fixture.FrameworkDefaultOutputFormatterTypes()),
                    "WHAT: the output formatter list differs from the framework default. WHY: the document set-up must not change what the server sends. HOW: trim the document only, never the formatters.");
                Assert.That(fixture.ActionsThatFixTheirAnswerMediaType(), Is.Empty,
                    "WHAT: an action declares the media type of its answer. WHY: that changes what the server sends for a client asking for another type. HOW: trim the document only, never add Produces.");
                Assert.That(fixture.ApplicationJsonConverterTypes(), Is.EquivalentTo(ApplicationJsonConverters),
                    "WHAT: the application JSON options changed. WHY: the wire format must stay identical. HOW: keep the enum-as-string and UTC date converters.");
            }
        }

        [Test]
        public void Server_answers_json_when_any_type_is_accepted_and_keeps_its_reply_to_a_plain_text_request()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(fixture.ContentTypeSentForVersionUpdateAnswer("*/*"), Does.StartWith("application/json"));
                Assert.That(fixture.ContentTypeSentForDeliveryAnswer("*/*"), Does.StartWith("application/json"));
                Assert.That(fixture.ContentTypeSentForVersionUpdateAnswer("text/plain"), Is.EqualTo(ContentTypeSentForPlainTextRequestRecordedBeforeTheChange),
                    "WHAT: the content type for a plain text request to the update check changed. WHY: the document set-up must not change the wire. HOW: do not add Produces or remove formatters.");
                Assert.That(fixture.ContentTypeSentForDeliveryAnswer("text/plain"), Is.EqualTo(ContentTypeSentForPlainTextRequestRecordedBeforeTheChange),
                    "WHAT: the content type for a plain text request to a delivery answer changed. WHY: same. HOW: same.");
            }
        }
    }
}
