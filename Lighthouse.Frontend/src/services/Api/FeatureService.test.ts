import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { IFeature } from "../../models/Feature";
import { ApiError } from "./ApiError";
import { FeatureService } from "./FeatureService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

describe("FeatureService", () => {
	let featureService: FeatureService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		featureService = new FeatureService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	describe("getFeaturesByIds", () => {
		it("should return empty array when no feature IDs are provided", async () => {
			// Act
			const features = await featureService.getFeaturesByIds([]);

			// Assert
			expect(features).toEqual([]);
			expect(mockedAxios.get).not.toHaveBeenCalled();
		});

		it("should return empty array when null/undefined is provided", async () => {
			// Act
			const features = await featureService.getFeaturesByIds(
				null as unknown as number[],
			);

			// Assert
			expect(features).toEqual([]);
			expect(mockedAxios.get).not.toHaveBeenCalled();
		});

		it("should get features by IDs when valid IDs are provided", async () => {
			// Arrange
			const featureIds = [1, 2];
			const date = new Date();

			const mockResponse: IFeature[] = [
				{
					name: "Feature 1",
					id: 1,
					referenceId: "FTR-1",
					state: "In Progress",
					type: "Feature",
					size: 12,
					lastUpdated: date,
					isUsingDefaultFeatureSize: false,
					owningTeam: "",
					parentWorkItemReference: "",
					projects: [{ id: 1, name: "Project A" }],
					remainingWork: { 1: 5 },
					totalWork: { 1: 10 },
					forecasts: [
						{
							probability: 0.85,
							expectedDate: date,
						},
					],
					url: "https://example.com/feature/1",
					stateCategory: "Doing",
					startedDate: date,
					closedDate: new Date(),
					cycleTime: 5,
					workItemAge: 10,
					getRemainingWorkForFeature: () => 5,
					getRemainingWorkForTeam: () => 5,
					getTotalWorkForFeature: () => 10,
					getTotalWorkForTeam: () => 10,
					isBlocked: false,
				},
				{
					name: "Feature 2",
					id: 2,
					referenceId: "FTR-2",
					state: "In Progress",
					type: "Feature",
					size: 12,
					owningTeam: "",
					lastUpdated: date,
					isUsingDefaultFeatureSize: true,
					parentWorkItemReference: "",
					projects: [{ id: 1, name: "Project A" }],
					remainingWork: { 1: 3 },
					totalWork: { 1: 8 },
					forecasts: [
						{
							probability: 0.9,
							expectedDate: date,
						},
					],
					url: "https://example.com/feature/2",
					stateCategory: "Doing",
					startedDate: date,
					closedDate: new Date(),
					cycleTime: 3,
					workItemAge: 7,
					getRemainingWorkForFeature: () => 3,
					getRemainingWorkForTeam: () => 3,
					getTotalWorkForFeature: () => 8,
					getTotalWorkForTeam: () => 8,
					isBlocked: false,
				},
			];

			const expectedUrl = "/features/ids?featureIds=1&featureIds=2";
			mockedAxios.get.mockResolvedValueOnce({ data: mockResponse });

			// Act
			const features = await featureService.getFeaturesByIds(featureIds);

			// Assert
			expect(features).toHaveLength(2);
			expect(features[0].id).toBe(1);
			expect(features[1].id).toBe(2);
			expect(mockedAxios.get).toHaveBeenCalledWith(expectedUrl);
		});

		it("should get single feature by ID", async () => {
			// Arrange
			const featureIds = [1];
			const date = new Date();

			const mockResponse: IFeature[] = [
				{
					name: "Feature 1",
					id: 1,
					referenceId: "FTR-1",
					state: "In Progress",
					type: "Feature",
					size: 12,
					lastUpdated: date,
					isUsingDefaultFeatureSize: false,
					owningTeam: "",
					parentWorkItemReference: "",
					projects: [{ id: 1, name: "Project A" }],
					remainingWork: { 1: 5 },
					totalWork: { 1: 10 },
					forecasts: [
						{
							probability: 0.85,
							expectedDate: date,
						},
					],
					url: "https://example.com/feature/1",
					stateCategory: "Doing",
					startedDate: date,
					closedDate: new Date(),
					cycleTime: 5,
					workItemAge: 10,
					getRemainingWorkForFeature: () => 5,
					getRemainingWorkForTeam: () => 5,
					getTotalWorkForFeature: () => 10,
					getTotalWorkForTeam: () => 10,
					isBlocked: false,
				},
			];

			const expectedUrl = "/features/ids?featureIds=1";
			mockedAxios.get.mockResolvedValueOnce({ data: mockResponse });

			// Act
			const features = await featureService.getFeaturesByIds(featureIds);

			// Assert
			expect(features).toHaveLength(1);
			expect(features[0].id).toBe(1);
			expect(mockedAxios.get).toHaveBeenCalledWith(expectedUrl);
		});
	});

	it("should preserve null started/closed dates instead of coercing them to epoch", async () => {
		const openFeature = {
			name: "Open Feature",
			id: 7,
			referenceId: "FTR-7",
			state: "In Progress",
			type: "Feature",
			size: 5,
			lastUpdated: new Date(),
			isUsingDefaultFeatureSize: false,
			owningTeam: "",
			parentWorkItemReference: "",
			projects: [],
			remainingWork: { 1: 5 },
			totalWork: { 1: 10 },
			forecasts: [],
			url: "",
			stateCategory: "Doing",
			startedDate: null,
			closedDate: null,
			cycleTime: 0,
			workItemAge: 3,
			isBlocked: false,
		};
		mockedAxios.get.mockResolvedValueOnce({ data: [openFeature] });

		const features = await featureService.getFeaturesByIds([7]);

		expect(features[0].startedDate).toBeNull();
		expect(features[0].closedDate).toBeNull();
	});

	// The response is parsed against a schema that drops anything it does not name, so a field the
	// server sends and the schema omits vanishes without an error anywhere.
	it("should keep the dependencies the server named, and read none as waiting on nothing", async () => {
		const waitingFeature = {
			name: "Waiting Feature",
			id: 8,
			referenceId: "FTR-8",
			state: "In Progress",
			type: "Feature",
			size: 5,
			lastUpdated: new Date(),
			isUsingDefaultFeatureSize: false,
			owningTeam: "",
			parentWorkItemReference: "",
			projects: [],
			remainingWork: { 1: 5 },
			totalWork: { 1: 10 },
			forecasts: [],
			url: "",
			stateCategory: "Doing",
			startedDate: null,
			closedDate: null,
			cycleTime: 0,
			workItemAge: 3,
			isBlocked: false,
			dependsOn: [
				{
					referenceId: "FTR-1",
					name: "Rebuild the search index",
					url: "https://tracker.example/FTR-1",
					source: "TrackerLink",
					notHonouredReason: null,
					blockerPositionedBelow: false,
					isWithheld: false,
				},
				{
					referenceId: "FTR-2",
					name: "Retire the legacy importer",
					url: null,
					source: "TrackerLink",
					notHonouredReason: "InALoop",
					blockerPositionedBelow: false,
					isWithheld: false,
				},
			],
		};
		const unresolvedFeature = {
			...waitingFeature,
			id: 9,
			referenceId: "FTR-9",
		};
		delete (unresolvedFeature as { dependsOn?: unknown[] }).dependsOn;
		mockedAxios.get.mockResolvedValueOnce({
			data: [waitingFeature, unresolvedFeature],
		});

		const features = await featureService.getFeaturesByIds([8, 9]);

		expect(features[0].dependsOn).toHaveLength(2);
		expect(features[0].dependsOn?.[1].notHonouredReason).toBe("InALoop");
		expect(features[0].dependsOn?.[1].url).toBeNull();
		expect(features[1].dependsOn).toEqual([]);
	});

	it("should reject a feature response missing required fields with a structured ApiError", async () => {
		const driftedResponse = [
			{ id: 1, name: "Feature 1", referenceId: "FTR-1" },
		];
		mockedAxios.get.mockResolvedValueOnce({ data: driftedResponse });

		const error = await featureService
			.getFeaturesByIds([1])
			.catch((caught: unknown) => caught);

		expect(error).toBeInstanceOf(ApiError);
		expect((error as ApiError).code).toBe("INVALID_RESPONSE");
		expect((error as ApiError).technicalDetails).toContain("remainingWork");
	});

	describe("getFeaturesByReferences", () => {
		it("should get parent features by reference ids", async () => {
			// Arrange
			const referenceIds = ["FTR-1", "FTR-2"];
			const date = new Date();

			// Mock feature data similar to how Feature objects would be structured
			const mockResponse: IFeature[] = [
				{
					name: "Feature 1",
					id: 1,
					referenceId: "FTR-1",
					state: "In Progress",
					type: "Feature",
					size: 12,
					lastUpdated: date,
					isUsingDefaultFeatureSize: false,
					owningTeam: "",
					parentWorkItemReference: "",
					projects: [{ id: 1, name: "Project A" }],
					remainingWork: { 1: 5 },
					totalWork: { 1: 10 },
					forecasts: [
						{
							probability: 0.85,
							expectedDate: date,
						},
					],
					url: "https://example.com/feature/1",
					stateCategory: "Doing",
					startedDate: date,
					closedDate: new Date(),
					cycleTime: 5,
					workItemAge: 10,
					getRemainingWorkForFeature: () => 5,
					getRemainingWorkForTeam: () => 5,
					getTotalWorkForFeature: () => 10,
					getTotalWorkForTeam: () => 10,
					isBlocked: false,
				},
				{
					name: "Feature 2",
					id: 2,
					referenceId: "FTR-2",
					state: "In Progress",
					type: "Feature",
					size: 12,
					owningTeam: "",
					lastUpdated: date,
					isUsingDefaultFeatureSize: true,
					parentWorkItemReference: "",
					projects: [{ id: 1, name: "Project A" }],
					remainingWork: { 1: 3 },
					totalWork: { 1: 8 },
					forecasts: [
						{
							probability: 0.9,
							expectedDate: date,
						},
					],
					url: "https://example.com/feature/2",
					stateCategory: "Doing",
					startedDate: date,
					closedDate: new Date(),
					cycleTime: 3,
					workItemAge: 7,
					getRemainingWorkForFeature: () => 3,
					getRemainingWorkForTeam: () => 3,
					getTotalWorkForFeature: () => 8,
					getTotalWorkForTeam: () => 8,
					isBlocked: false,
				},
			];

			// Setup the mock to return our data
			const expectedUrl =
				"/features/references?featureReferences=FTR-1&featureReferences=FTR-2";
			mockedAxios.get.mockResolvedValueOnce({ data: mockResponse });

			// Act
			const features =
				await featureService.getFeaturesByReferences(referenceIds);

			// Assert
			expect(features).toHaveLength(2);
			expect(features[0].referenceId).toBe("FTR-1");
			expect(features[1].referenceId).toBe("FTR-2");
			expect(mockedAxios.get).toHaveBeenCalledWith(expectedUrl);
		});
	});

	describe("getFeatureList", () => {
		const theAnswer = () => ({
			features: [
				{
					name: "Checkout redesign",
					id: 11,
					referenceId: "NW-1",
					state: "In Progress",
					type: "Epic",
					size: 5,
					lastUpdated: new Date(),
					isUsingDefaultFeatureSize: false,
					owningTeam: "",
					parentWorkItemReference: "ST-1",
					projects: [],
					remainingWork: { 1: 5 },
					totalWork: { 1: 8 },
					forecasts: [],
					url: "",
					stateCategory: "Doing",
					startedDate: null,
					closedDate: null,
					cycleTime: 0,
					workItemAge: 3,
					isBlocked: false,
				},
			],
			parents: [
				{
					referenceId: "ST-1",
					name: "Platform 2027",
					url: "https://northwind.example/browse/ST-1",
				},
			],
			activeWork: [{ teamId: 1, featureReferenceIds: ["NW-1"] }],
		});

		it.each([
			[
				"unit on level 2",
				{ kind: "upper", level: 2, id: 2 },
				"/levels/2/units/2/items",
			],
			[
				"unit on level 3",
				{ kind: "upper", level: 3, id: 8 },
				"/levels/3/units/8/items",
			],
			["team", { kind: "team", id: 3 }, "/teams/3/feature-list"],
		] as const)(
			"should ask for a %s's list at its own address and read rows, parents and active work from the answer",
			async (_name, owner, expectedUrl) => {
				mockedAxios.get.mockResolvedValueOnce({ data: theAnswer() });

				const list = await featureService.getFeatureList(
					owner as unknown as Parameters<
						typeof featureService.getFeatureList
					>[0],
				);

				expect(mockedAxios.get).toHaveBeenCalledWith(expectedUrl);
				expect(list.features).toHaveLength(1);
				expect(list.features[0].getRemainingWorkForFeature()).toBe(5);
				expect(list.features[0].referenceId).toBe("NW-1");
				expect(list.parents.map((parent) => parent.name)).toEqual([
					"Platform 2027",
				]);
				expect(list.activeWork).toEqual([
					{ teamId: 1, featureReferenceIds: ["NW-1"] },
				]);
			},
		);
	});

	describe("getFeatureWorkItems", () => {
		const aChild = {
			id: 11,
			referenceId: "STORY-11",
			name: "Story 11",
			type: "Story",
			state: "Doing",
			stateCategory: "Doing",
			url: "https://example.com/story/11",
			startedDate: "2026-09-01T10:00:00Z",
			closedDate: "2026-09-03T10:00:00Z",
			cycleTime: 2,
			workItemAge: 4,
			parentWorkItemReference: "FTR-1",
			isBlocked: false,
			estimate: { value: 5, displayValue: "5", unit: "Story Points" },
		};

		it("should read the children the reader may open and how many were left out", async () => {
			mockedAxios.get.mockResolvedValueOnce({
				data: { items: [aChild], hiddenCount: 3 },
			});

			const children = await featureService.getFeatureWorkItems(1);

			expect(children).toEqual({
				items: [
					{
						...aChild,
						startedDate: new Date("2026-09-01T10:00:00Z"),
						closedDate: new Date("2026-09-03T10:00:00Z"),
					},
				],
				hiddenCount: 3,
			});
			expect(mockedAxios.get).toHaveBeenCalledWith("/features/1/workitems");
		});

		// Without the number the page would show a shortened list as if it were the whole.
		it("should refuse children that come without how many were left out", async () => {
			mockedAxios.get.mockResolvedValueOnce({ data: { items: [aChild] } });

			await expect(featureService.getFeatureWorkItems(1)).rejects.toMatchObject(
				{ code: "INVALID_RESPONSE" },
			);
		});
	});
});
