import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	type IWorkTrackingSystemConnection,
	WorkTrackingSystemConnection,
} from "../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWriteBackMappingDefinition } from "../../models/WorkTracking/WriteBackMappingDefinition";
import {
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../models/WorkTracking/WriteBackMappingDefinition";
import { WorkTrackingSystemService } from "./WorkTrackingSystemService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

describe("WorkTrackingSystemService", () => {
	let workTrackingSystemService: WorkTrackingSystemService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		workTrackingSystemService = new WorkTrackingSystemService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it("should get configured work tracking systems", async () => {
		const mockResponse: IWorkTrackingSystemConnection[] = [
			{
				id: 2,
				name: "Azure DevOps",
				workTrackingSystem: "AzureDevOps",
				authenticationMethodKey: "ado.pat",
				additionalFieldDefinitions: [],
				writeBackMappingDefinitions: [],
				workTrackingSystemGetDataRetrievalDisplayName: () => "WIQL Query",
				options: [
					{
						key: "apiToken",
						value: "adoToken",
						isSecret: true,
						isOptional: false,
					},
				],
			},
		];

		mockedAxios.get.mockResolvedValueOnce({ data: mockResponse });

		const configuredSystems =
			await workTrackingSystemService.getConfiguredWorkTrackingSystems();

		expect(configuredSystems).toEqual([
			new WorkTrackingSystemConnection({
				name: "Azure DevOps",
				workTrackingSystem: "AzureDevOps",
				options: [
					{
						key: "apiToken",
						value: "adoToken",
						isSecret: true,
						isOptional: false,
					},
				],
				id: 2,
				authenticationMethodKey: "ado.pat",
				additionalFieldDefinitions: [],
			}),
		]);
		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/worktrackingsystemconnections",
		);
	});

	it("reads the summary from its own endpoint as a connection without options", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: [
				{
					id: 4,
					name: "Jira Cloud",
					workTrackingSystem: "Jira",
					additionalFieldDefinitions: [
						{ id: 9, displayName: "Size", reference: "customfield_1" },
					],
					defaults: { parentOverrideForTeams: 9 },
					supportedDefaults: ["parentOverrideForTeams"],
				},
			],
		});

		const [summary] = await workTrackingSystemService.getConnectionSummaries();

		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/worktrackingsystemconnections/summary",
		);
		expect(summary).toBeInstanceOf(WorkTrackingSystemConnection);
		expect(summary.options).toEqual([]);
		expect(summary.workTrackingSystemGetDataRetrievalDisplayName()).toBe(
			"JQL Query",
		);
		expect(summary.additionalFieldDefinitions).toHaveLength(1);
		expect(summary.defaults).toEqual({ parentOverrideForTeams: 9 });
		expect(summary.supportedDefaults).toEqual(["parentOverrideForTeams"]);
	});

	it("should deserialize requiresReconnect flag from configured-connections response", async () => {
		const mockResponse: (IWorkTrackingSystemConnection & {
			requiresReconnect?: boolean;
		})[] = [
			{
				id: 7,
				name: "Stale OAuth Jira",
				workTrackingSystem: "Jira",
				options: [],
				authenticationMethodKey: "jira.oauth",
				additionalFieldDefinitions: [],
				writeBackMappingDefinitions: [],
				workTrackingSystemGetDataRetrievalDisplayName: () => "JQL Query",
				requiresReconnect: true,
			},
		];

		mockedAxios.get.mockResolvedValueOnce({ data: mockResponse });

		const configuredSystems =
			await workTrackingSystemService.getConfiguredWorkTrackingSystems();

		expect(configuredSystems[0].requiresReconnect).toBe(true);
	});

	describe("writeBackMappingDefinitions enum serialization", () => {
		it("should deserialize string enum values from API response to numeric enums", async () => {
			const mockResponse = [
				{
					id: 1,
					name: "ADO",
					workTrackingSystem: "AzureDevOps",
					options: [],
					authenticationMethodKey: "ado.pat",
					additionalFieldDefinitions: [],
					writeBackMappingDefinitions: [
						{
							id: 1,
							valueSource: "FeatureSize",
							appliesTo: "Portfolio",
							additionalFieldDefinitionId: 10,
							targetValueType: "Date",
							dateFormat: null,
						},
						{
							id: 2,
							valueSource: "ForecastPercentile85",
							appliesTo: "Portfolio",
							additionalFieldDefinitionId: 20,
							targetValueType: "FormattedText",
							dateFormat: "yyyy-MM-dd",
						},
					],
				},
			];

			mockedAxios.get.mockResolvedValueOnce({ data: mockResponse });

			const systems =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();

			const mappings = systems[0].writeBackMappingDefinitions ?? [];
			expect(mappings).toHaveLength(2);

			expect(mappings[0].valueSource).toBe(WriteBackValueSource.FeatureSize);
			expect(mappings[0].appliesTo).toBe(WriteBackAppliesTo.Portfolio);
			expect(mappings[0].targetValueType).toBe(WriteBackTargetValueType.Date);

			expect(mappings[1].valueSource).toBe(
				WriteBackValueSource.ForecastPercentile85,
			);
			expect(mappings[1].targetValueType).toBe(
				WriteBackTargetValueType.FormattedText,
			);
		});

		const aMapping = (
			valueSource: WriteBackValueSource,
		): IWriteBackMappingDefinition => ({
			id: -1,
			valueSource,
			appliesTo: WriteBackAppliesTo.Portfolio,
			additionalFieldDefinitionId: 10,
			targetValueType: WriteBackTargetValueType.Date,
			dateFormat: null,
		});

		// A tab left open across an upgrade holds a bundle that has never heard of a source the server
		// added. Sending it as undefined would have JSON drop the field, and the server reads a missing
		// value as the first member of the enum - so a field set up to receive a forecasted start date
		// would begin receiving work item age, from an edit to another mapping of the same level.
		it("refuses to save a write-back mapping whose source this build does not know", async () => {
			await expect(
				workTrackingSystemService.saveWriteBackMappings(
					1,
					WriteBackAppliesTo.Portfolio,
					{
						// A member number no released build has, standing in for one a later server added.
						mappings: [aMapping(99 as WriteBackValueSource)],
						concurrencyToken: "token-1",
					},
				),
			).rejects.toThrow(
				"This page cannot save a write-back mapping it does not recognise. Reload the page to pick up the current version, then try again.",
			);

			// Nothing reached the server, so the stored mapping is exactly as the admin left it.
			expect(mockedAxios.put).not.toHaveBeenCalled();
		});

		it("saves one level's mappings by name under that level's route, and reads the answer back", async () => {
			mockedAxios.put.mockResolvedValueOnce({
				data: {
					concurrencyToken: "token-2",
					mappings: [
						{
							id: 5,
							valueSource: "FeatureSize",
							appliesTo: "Portfolio",
							additionalFieldDefinitionId: 10,
							targetValueType: "Date",
							dateFormat: null,
						},
					],
				},
			});

			const stored = await workTrackingSystemService.saveWriteBackMappings(
				1,
				WriteBackAppliesTo.Portfolio,
				{
					mappings: [aMapping(WriteBackValueSource.FeatureSize)],
					concurrencyToken: "token-1",
				},
			);

			expect(mockedAxios.put).toHaveBeenCalledWith(
				"/worktrackingsystemconnections/1/write-back-mappings/Portfolio",
				{
					concurrencyToken: "token-1",
					mappings: [
						{
							id: -1,
							valueSource: "FeatureSize",
							additionalFieldDefinitionId: 10,
							targetValueType: "Date",
							dateFormat: null,
						},
					],
				},
			);
			expect(stored.mappings).toEqual([
				{ ...aMapping(WriteBackValueSource.FeatureSize), id: 5 },
			]);
		});

		it("should pass through numeric enum values that are already numeric", async () => {
			const mockResponse = [
				{
					id: 1,
					name: "ADO",
					workTrackingSystem: "AzureDevOps",
					options: [],
					authenticationMethodKey: "ado.pat",
					additionalFieldDefinitions: [],
					writeBackMappingDefinitions: [
						{
							id: 1,
							valueSource: 1,
							appliesTo: 1,
							additionalFieldDefinitionId: 50,
							targetValueType: 0,
							dateFormat: null,
						},
					],
				},
			];

			mockedAxios.get.mockResolvedValueOnce({ data: mockResponse });

			const systems =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();

			const [mapping] = systems[0].writeBackMappingDefinitions ?? [];
			expect(mapping.valueSource).toBe(WriteBackValueSource.FeatureSize);
			expect(mapping.appliesTo).toBe(WriteBackAppliesTo.Portfolio);
			expect(mapping.targetValueType).toBe(WriteBackTargetValueType.Date);
		});
	});

	// The connection page asks whether to update the Teams and Portfolios on a connection
	// whose Additional Fields changed, so it needs to know how many there are, and to be able to save
	// while leaving their updates to the next scheduled run.
	describe("what the question after an Additional Fields change needs from the server", () => {
		const nordwindJiraDc: IWorkTrackingSystemConnection = {
			id: 7,
			name: "Nordwind Jira DC",
			workTrackingSystem: "Jira",
			authenticationMethodKey: "jira.cloud",
			options: [],
			additionalFieldDefinitions: [
				{ id: 11, displayName: "Fix Versions", reference: "fixVersions" },
			],
			writeBackMappingDefinitions: [],
			workTrackingSystemGetDataRetrievalDisplayName: () => "JQL Query",
		};

		it("keeps how many Teams and Portfolios use each connection from the list of connections", async () => {
			mockedAxios.get.mockResolvedValueOnce({
				data: [{ ...nordwindJiraDc, usedBy: { teams: 4, portfolios: 2 } }],
			});

			const [connection] =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();

			expect((connection as { usedBy?: unknown }).usedBy).toEqual({
				teams: 4,
				portfolios: 2,
			});
		});

		it("keeps the connection's defaults and the defaults it offers, leaving out one this page does not know", async () => {
			mockedAxios.get.mockResolvedValueOnce({
				data: [
					{
						...nordwindJiraDc,
						defaults: { parentOverrideForTeams: 11 },
						supportedDefaults: ["parentOverrideForTeams", "aDefaultFromLater"],
					},
				],
			});

			const [connection] =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();

			expect(connection.defaults).toEqual({ parentOverrideForTeams: 11 });
			expect(connection.supportedDefaults).toEqual(["parentOverrideForTeams"]);
		});

		it("keeps a default's list of parent sources, the tracker's own parent included", async () => {
			const theList = [
				{ kind: "TrackerParent" },
				{ kind: "AdditionalField", additionalFieldDefinitionId: 11 },
			];
			mockedAxios.get.mockResolvedValueOnce({
				data: [
					{ ...nordwindJiraDc, defaults: { parentSourcesForTeams: theList } },
				],
			});

			const [connection] =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();

			expect(connection.defaults?.parentSourcesForTeams).toEqual(theList);
		});

		it("keeps every default the connection names, for Teams and Portfolios alike", async () => {
			mockedAxios.get.mockResolvedValueOnce({
				data: [
					{
						...nordwindJiraDc,
						defaults: {
							parentOverrideForTeams: 11,
							parentOverrideForPortfolios: 12,
							aDefaultFromLater: 13,
						},
					},
				],
			});

			const [connection] =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();

			expect(connection.defaults).toEqual({
				parentOverrideForTeams: 11,
				parentOverrideForPortfolios: 12,
			});
		});

		it("reads each Estimation default as its whole bundle, filling the parts the server left out", async () => {
			mockedAxios.get.mockResolvedValueOnce({
				data: [
					{
						...nordwindJiraDc,
						defaults: {
							estimationForTeams: {
								additionalFieldDefinitionId: 21,
								unit: "Sizes",
								useNonNumericEstimation: true,
								estimationCategoryValues: ["S", "M"],
							},
							estimationForPortfolios: { additionalFieldDefinitionId: null },
						},
					},
				],
			});

			const [connection] =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();

			expect(connection.defaults).toEqual({
				estimationForTeams: {
					additionalFieldDefinitionId: 21,
					unit: "Sizes",
					useNonNumericEstimation: true,
					estimationCategoryValues: ["S", "M"],
				},
				estimationForPortfolios: {
					additionalFieldDefinitionId: null,
					unit: null,
					useNonNumericEstimation: false,
					estimationCategoryValues: [],
				},
			});
		});
	});

	describe("a save the server refuses", () => {
		it("carries the refusal's reason and its sentence to the page", async () => {
			const detail =
				'"Caused by" cannot be removed. It is the Teams\' Parent sources default, and Ledger uses it as its own. Nothing was saved.';
			mockedAxios.isAxiosError.mockReturnValue(true);
			mockedAxios.put.mockRejectedValue({
				isAxiosError: true,
				message: "Request failed with status code 409",
				response: {
					status: 409,
					data: {
						title: "An Additional Field this save removes is still in use.",
						detail,
						code: "additional-field-in-use",
					},
				},
			});

			await expect(
				workTrackingSystemService.saveAdditionalFields(7, {
					concurrencyToken: "token-1",
					fields: [],
					startUpdates: false,
				}),
			).rejects.toMatchObject({
				code: 409,
				problemCode: "additional-field-in-use",
				message: detail,
			});
		});
	});
});
