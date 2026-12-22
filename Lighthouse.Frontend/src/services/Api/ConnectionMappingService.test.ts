import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ConnectionMappingService } from "./ConnectionMappingService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

const theMapping = {
	connectionId: 4,
	usesItemTypes: true,
	version: "Team=abc",
	levels: [
		{
			level: 1,
			unitCount: 2,
			types: [{ name: "Story", onBothLevels: true }],
		},
	],
};

const aReader = { level: 1, id: 7, name: "Squad A" };

describe("ConnectionMappingService", () => {
	let service: ConnectionMappingService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		service = new ConnectionMappingService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it("reads the mapping of one connection with every level, type and the version to send back", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: theMapping });

		expect(await service.getMapping(4)).toEqual(theMapping);
		expect(mockedAxios.get).toHaveBeenCalledWith("/connection-mappings/4");
	});

	it("reads who reads a type on a level, asking for the type as a query and the level as a path part", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: [aReader] });

		expect(await service.getReaders(4, 2, "User Story")).toEqual([aReader]);
		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/connection-mappings/4/levels/2/readers",
			{ params: { type: "User Story" } },
		);
	});

	it("adds a type, sending the version the read answered", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await service.addType(4, 1, "Task", "Team=abc");

		expect(mockedAxios.post).toHaveBeenCalledWith(
			"/connection-mappings/4/levels/1/types",
			{ type: "Task", version: "Team=abc" },
		);
	});

	it("removes a type, naming the units the admin confirmed", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await service.removeType(4, 1, "Spike", "Team=abc", [{ level: 1, id: 7 }]);

		expect(mockedAxios.post).toHaveBeenCalledWith(
			"/connection-mappings/4/levels/1/removals",
			{
				type: "Spike",
				version: "Team=abc",
				confirmedUnits: [{ level: 1, id: 7 }],
			},
		);
	});

	it.each([
		[
			"a level without its unit count",
			{ ...theMapping, levels: [{ level: 1, types: [] }] },
		],
		[
			"a type without its both-levels flag",
			{
				...theMapping,
				levels: [{ level: 1, unitCount: 0, types: [{ name: "Story" }] }],
			},
		],
		["a mapping without its version", { ...theMapping, version: undefined }],
	])("refuses %s rather than showing it", async (_, mapping) => {
		mockedAxios.get.mockResolvedValueOnce({ data: mapping });

		await expect(service.getMapping(4)).rejects.toThrow();
	});

	it("refuses a reader without its name", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: [{ level: 1, id: 7 }],
		});

		await expect(service.getReaders(4, 1, "Story")).rejects.toThrow();
	});

	it("reads what copying another connection's mapping would change, asking for the source as a query on the target's route", async () => {
		const preview = {
			targetConnectionId: 4,
			sourceConnectionId: 9,
			targetVersion: "t1",
			sourceVersion: "s1",
			levels: theMapping.levels,
			removed: [{ level: 1, type: "Spike" }],
			stopReading: [{ level: 1, id: 7, name: "Squad A", types: ["Spike"] }],
			leftWithNone: [],
			alreadyTheSame: false,
		};
		mockedAxios.get.mockResolvedValueOnce({ data: preview });

		expect(await service.getCopyPreview(4, 9)).toEqual(preview);
		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/connection-mappings/4/copy-preview",
			{ params: { from: 9 } },
		);
	});

	it("refuses a copy preview without its versions", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: { removed: [] } });

		await expect(service.getCopyPreview(4, 9)).rejects.toThrow();
	});

	it("copies a mapping, sending the source, both versions the preview answered and the confirmed units", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await service.copyMapping(4, 9, "t1", "s1", [{ level: 1, id: 7 }]);

		expect(mockedAxios.post).toHaveBeenCalledWith(
			"/connection-mappings/4/copies",
			{
				from: 9,
				targetVersion: "t1",
				sourceVersion: "s1",
				confirmedUnits: [{ level: 1, id: 7 }],
			},
		);
	});

	it("fails a copy the server refused", async () => {
		mockedAxios.post.mockRejectedValueOnce(new Error("refused"));

		await expect(service.copyMapping(4, 9, "t", "s", [])).rejects.toThrow();
	});

	it("reads the types a new connection of a tracker starts with, asking for the tracker as a query", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: [
				{ level: 1, types: ["Story", "Bug"] },
				{ level: 2, types: ["Epic"] },
			],
		});

		expect(await service.getProposals("Jira")).toEqual([
			{ level: 1, types: ["Story", "Bug"] },
			{ level: 2, types: ["Epic"] },
		]);
		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/connection-mappings/proposals",
			{ params: { tracker: "Jira" } },
		);
	});

	it("refuses proposals that are not a list of levels with types", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: [{ level: 1 }] });

		await expect(service.getProposals("Jira")).rejects.toThrow();
	});

	it("sends the lists the admin kept for a connection as its starting types", async () => {
		mockedAxios.put.mockResolvedValueOnce({ data: undefined });

		await service.setStartingTypes(4, [{ level: 1, types: ["Story"] }]);

		expect(mockedAxios.put).toHaveBeenCalledWith(
			"/connection-mappings/4/starting-types",
			{ levels: [{ level: 1, types: ["Story"] }] },
		);
	});

	it.each([
		{
			when: "with the version it read",
			version: "v-1",
			sentVersion: { version: "v-1" },
		},
		{
			when: "without a version while the level holds nothing yet",
			version: undefined,
			sentVersion: {},
		},
	])("saves one level's defaults $when", async ({ version, sentVersion }) => {
		mockedAxios.put.mockResolvedValueOnce({ data: undefined });

		await service.saveLevelDefaults(
			4,
			2,
			{ dependencyField: 13 },
			version,
			true,
		);

		expect(mockedAxios.put.mock.calls).toStrictEqual([
			[
				"/connection-mappings/4/levels/2/defaults",
				{ dependencyField: 13, ...sentVersion, startUpdates: true },
			],
		]);
	});
});
