using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.API.WriteBack
{
    public class ConnectionWriteBackRefusalsTest
    {
        private const string NoTargetText = "An additional field is required for every write-back mapping.";

        private const string DuplicateOfFieldOneText = "Duplicate additional field (id: 1) found for the same scope. Each mapping must target a unique field per scope.";

        private Mock<IConnectionStore> store;
        private Mock<IConnectionReader> reader;
        private Mock<ILicenseService> licence;
        private Mock<IConnectionSaveService> saveService;
        private WorkTrackingSystemConnection storedConnection;

        [SetUp]
        public void Setup()
        {
            store = new Mock<IConnectionStore>();
            reader = new Mock<IConnectionReader>();
            licence = new Mock<ILicenseService>();
            saveService = new Mock<IConnectionSaveService>();

            storedConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Connection" };
            storedConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Option", Value = "Value" });
            saveService.Setup(s => s.Open(12, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ConnectionSaveHandle(storedConnection));
            saveService.Setup(s => s.Commit(It.IsAny<ConnectionSaveHandle>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ConnectionSaveOutcome([]));
        }

        private static IEnumerable<TestCaseData> BrokenMappingSets()
        {
            yield return Set("a target that no field of the connection explains",
                () => ConnectionHolding(Mapping(fieldId: -5)),
                "The write-back mapping targets an unknown additional field (id: -5).");

            yield return Set("a mapping that names no target at all",
                () => ConnectionHolding(Mapping(fieldId: null)),
                NoTargetText);

            yield return Set("a forecast written as formatted text without a date format",
                () => ConnectionHolding(Mapping(fieldId: 1, source: WriteBackValueSource.ForecastPercentile85, appliesTo: WriteBackAppliesTo.Portfolio, formatted: true, dateFormat: null)),
                "DateFormat is required when TargetValueType is FormattedText for forecast sources (field id: '1').");

            yield return Set("a date format that .NET cannot render",
                () => ConnectionHolding(Mapping(fieldId: 1, source: WriteBackValueSource.ForecastPercentile85, appliesTo: WriteBackAppliesTo.Portfolio, formatted: true, dateFormat: "x")),
                "DateFormat 'x' is not a date format .NET understands (field id: '1').");

            yield return Set("two mappings on the same field for the same owner",
                () => ConnectionHolding(Mapping(fieldId: 1), Mapping(fieldId: 1)),
                DuplicateOfFieldOneText);

            yield return Set("two mappings on one field that is new in the same request",
                () => ConnectionHolding([NewField(-1, "customfield_1")], Mapping(fieldId: -1), Mapping(fieldId: -1)),
                "Duplicate additional field (new field: 'customfield_1') found for the same scope. Each mapping must target a unique field per scope.");

            yield return Set("several broken mappings at once, each mapping's texts first and the duplicate last",
                () => ConnectionHolding(
                    Mapping(fieldId: null),
                    Mapping(fieldId: 1, source: WriteBackValueSource.ForecastPercentile85, appliesTo: WriteBackAppliesTo.Portfolio, formatted: true, dateFormat: null),
                    Mapping(fieldId: 1, source: WriteBackValueSource.ForecastPercentile85, appliesTo: WriteBackAppliesTo.Portfolio, formatted: true, dateFormat: "x")),
                NoTargetText,
                "DateFormat is required when TargetValueType is FormattedText for forecast sources (field id: '1').",
                "DateFormat 'x' is not a date format .NET understands (field id: '1').",
                "Duplicate additional field (id: 1) found for the same scope. Each mapping must target a unique field per scope.");
        }

        [TestCaseSource(nameof(BrokenMappingSets))]
        public async Task Refuse_with_the_exact_texts_before_any_licence_check_when_creating_a_connection_with_broken_mappings(Func<WorkTrackingSystemConnectionDto> submitted, string[] expectedTexts)
        {
            var result = await Create().CreateNewWorkTrackingSystemConnectionAsync(submitted());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(BodyOf(result), Is.EqualTo(expectedTexts), "Creating must refuse with exactly these texts in this order, so the settings screen and the clients keep showing the same refusal; make the create action ask the connection for its write-back refusals before anything else.");
                Assert.That(licence.Invocations, Is.Empty, "A refused mapping set must be turned down before the licence is asked; ask the connection first.");
                store.Verify(s => s.Add(It.IsAny<WorkTrackingSystemConnection>()), Times.Never());
                store.Verify(s => s.SaveChanges(), Times.Never());
            }
        }

        [TestCaseSource(nameof(BrokenMappingSets))]
        public async Task Refuse_with_the_exact_texts_before_any_licence_check_when_updating_a_connection_with_broken_mappings(Func<WorkTrackingSystemConnectionDto> submitted, string[] expectedTexts)
        {
            var result = await Update().UpdateWorkTrackingSystemConnectionAsync(12, submitted());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(BodyOf(result), Is.EqualTo(expectedTexts), "Updating must refuse with exactly these texts in this order; make the update action ask the connection for its write-back refusals.");
                Assert.That(licence.Invocations, Is.Empty, "A refused mapping set must be turned down before the licence is asked; ask the connection first.");
                saveService.Verify(s => s.Commit(It.IsAny<ConnectionSaveHandle>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never());
            }
        }

        [TestCaseSource(nameof(BrokenMappingSets))]
        public async Task Hand_the_updated_connection_the_same_refusals_the_update_gives(Func<WorkTrackingSystemConnectionDto> submitted, string[] expectedTexts)
        {
            await Update().UpdateWorkTrackingSystemConnectionAsync(12, submitted());

            Assert.That(RefusalsOf(storedConnection), Is.EqualTo(expectedTexts), "The connection must answer with the same list that the update refuses with; give the connection a public WriteBackMappingRefusals method that returns it.");
        }

        [Test]
        public async Task Save_a_connection_whose_mappings_are_complete_and_unique_when_creating()
        {
            licence.Setup(l => l.CanUsePremiumFeatures()).Returns(true);

            var result = await Create().CreateNewWorkTrackingSystemConnectionAsync(CompleteAndUniqueMappings());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>(), "A complete and unique mapping set must be accepted when creating.");
                store.Verify(s => s.Add(It.IsAny<WorkTrackingSystemConnection>()), Times.Once());
                store.Verify(s => s.SaveChanges(), Times.Once());
            }
        }

        [Test]
        public async Task Save_a_connection_whose_mappings_are_complete_and_unique_when_updating()
        {
            licence.Setup(l => l.CanUsePremiumFeatures()).Returns(true);

            var result = await Update().UpdateWorkTrackingSystemConnectionAsync(12, CompleteAndUniqueMappings());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>(), "A complete and unique mapping set must be accepted when updating.");
                saveService.Verify(s => s.Commit(It.IsAny<ConnectionSaveHandle>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once());
            }
        }

        [Test]
        public void Give_the_same_refusals_as_the_mapping_list_and_leave_the_mappings_alone_when_a_connection_is_asked_twice()
        {
            var cases = new (WriteBackMappingDefinition[] Mappings, string[] Texts)[]
            {
                ([], []),
                ([Mapping(fieldId: null)], [NoTargetText]),
                ([Mapping(fieldId: null), Mapping(fieldId: 1), Mapping(fieldId: 1)], [NoTargetText, DuplicateOfFieldOneText]),
            };

            foreach (var (mappings, texts) in cases)
            {
                var connection = new WorkTrackingSystemConnection();
                connection.WriteBackMappingDefinitions.AddRange(mappings);

                var first = RefusalsOf(connection);
                var second = RefusalsOf(connection);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(first, Is.EqualTo(texts), "The connection must answer for its own mappings.");
                    Assert.That(second, Is.EqualTo(first), "Asking twice must give the same list.");
                    Assert.That(connection.WriteBackMappingDefinitions, Is.EqualTo(mappings), "Asking must not change the mappings of the connection.");
                    Assert.That(first, Is.EqualTo(MappingListRefusals(mappings)), "The connection and the mapping list must agree; the connection hands its list to the collection.");
                }
            }
        }

        [TestCase("Lighthouse.Backend.API.Helpers.WriteBackMappingValidator")]
        [TestCase("Lighthouse.Backend.API.Helpers.WriteBackMappingValidationResult")]
        public void Keep_the_rule_on_the_connection_and_not_in_a_second_helper(string retiredHelperType)
        {
            var found = typeof(WorkTrackingSystemConnection).Assembly.GetType(retiredHelperType);

            Assert.That(found, Is.Null, $"{retiredHelperType} still exists, so the write-back rule has a second owner; delete it and let the connection answer.");
        }

        private static TestCaseData Set(string name, Func<WorkTrackingSystemConnectionDto> submitted, params string[] texts)
            => new TestCaseData(submitted, texts).SetArgDisplayNames(name);

        private WorkTrackingSystemConnectionsController Create()
            => ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionsController>(Provider());

        private WorkTrackingSystemConnectionController Update()
            => ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionController>(Provider());

        private ServicesOverMocks Provider()
            => new ServicesOverMocks(new Dictionary<Type, object>
            {
                [typeof(IConnectionStore)] = store.Object,
                [typeof(IConnectionReader)] = reader.Object,
                [typeof(ILicenseService)] = licence.Object,
                [typeof(IConnectionSaveService)] = saveService.Object,
                [typeof(IConnectionAddress)] = new ConnectionAddress(),
                [typeof(IPredefinedAdditionalFields)] = new PredefinedAdditionalFields(ConnectorFactoryWithoutPredefinedFields()),
            });

        private static IWorkTrackingConnectorFactory ConnectorFactoryWithoutPredefinedFields()
        {
            var connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(x => x.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(x => x.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);
            return factory.Object;
        }

        private static IReadOnlyList<string> BodyOf(ActionResult<WorkTrackingSystemConnectionDto> result)
        {
            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>(), "A broken mapping set must be answered with a bad request, not saved and not a licence refusal.");
            return (IReadOnlyList<string>)((BadRequestObjectResult)result.Result!).Value!;
        }

        private static IReadOnlyList<string> RefusalsOf(WorkTrackingSystemConnection connection)
        {
            var method = typeof(WorkTrackingSystemConnection).GetMethod("WriteBackMappingRefusals", BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes);
            Assert.That(method, Is.Not.Null, "The connection has no public WriteBackMappingRefusals method; add it so the connection answers for its own mappings.");
            Assert.That(method!.ReturnType, Is.EqualTo(typeof(IReadOnlyList<string>)), "WriteBackMappingRefusals must return the ordered refusal texts.");
            return (IReadOnlyList<string>)method.Invoke(connection, null)!;
        }

        private static IReadOnlyList<string> MappingListRefusals(WriteBackMappingDefinition[] mappings)
        {
            var collection = typeof(WorkTrackingSystemConnection).Assembly.GetType("Lighthouse.Backend.Models.WriteBack.WriteBackMappings");
            Assert.That(collection, Is.Not.Null, "There is no WriteBackMappings collection in the Models; create it to hold the rule.");
            var instance = Activator.CreateInstance(collection!, new List<WriteBackMappingDefinition>(mappings).AsReadOnly());
            return (IReadOnlyList<string>)collection!.GetMethod("Refusals", Type.EmptyTypes)!.Invoke(instance, null)!;
        }

        private static WorkTrackingSystemConnectionDto CompleteAndUniqueMappings()
            => ConnectionHolding(
                Mapping(fieldId: 1),
                Mapping(fieldId: 1, appliesTo: WriteBackAppliesTo.Portfolio),
                Mapping(fieldId: 2, source: WriteBackValueSource.ForecastPercentile85, appliesTo: WriteBackAppliesTo.Portfolio, formatted: true, dateFormat: "yyyy-MM-dd"));

        private static WorkTrackingSystemConnectionDto ConnectionHolding(params WriteBackMappingDefinition[] mappings)
            => ConnectionHolding([], mappings);

        private static WorkTrackingSystemConnectionDto ConnectionHolding(AdditionalFieldDefinitionDto[] fields, params WriteBackMappingDefinition[] mappings)
        {
            var dto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            dto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Value" });
            dto.AdditionalFieldDefinitions.AddRange(fields);
            dto.WriteBackMappingDefinitions.AddRange(mappings.Select(m => new WriteBackMappingDefinitionDto(m)));
            return dto;
        }

        private static AdditionalFieldDefinitionDto NewField(int placeholderId, string reference)
            => new() { Id = placeholderId, DisplayName = "New field", Reference = reference };

        private static WriteBackMappingDefinition Mapping(
            int? fieldId,
            WriteBackValueSource source = WriteBackValueSource.WorkItemAgeCycleTime,
            WriteBackAppliesTo appliesTo = WriteBackAppliesTo.Team,
            bool formatted = false,
            string? dateFormat = null)
            => new()
            {
                ValueSource = source,
                AppliesTo = appliesTo,
                AdditionalFieldDefinitionId = fieldId,
                TargetValueType = formatted ? WriteBackTargetValueType.FormattedText : WriteBackTargetValueType.Date,
                DateFormat = dateFormat,
            };

        private sealed class ServicesOverMocks(Dictionary<Type, object> chosen) : IServiceProvider
        {
            public object? GetService(Type serviceType)
            {
                if (chosen.TryGetValue(serviceType, out var held))
                {
                    return held;
                }

                if (serviceType is { IsClass: true, IsAbstract: false } && !serviceType.IsGenericTypeDefinition)
                {
                    return ActivatorUtilities.CreateInstance(this, serviceType);
                }

                if (!serviceType.IsInterface)
                {
                    return null;
                }

                var mock = (Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(serviceType))!;
                return mock.Object;
            }
        }
    }
}
