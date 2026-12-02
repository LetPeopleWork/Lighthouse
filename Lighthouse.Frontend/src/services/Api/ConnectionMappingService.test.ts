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
			level: "Team",
			unitCount: 2,
			types: [{ name: "Story", onBothLevels: true }],
		},
	],
};

const aReader = { level: "Team", id: 7, name: "Squad A" };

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

		expect(await service.getReaders(4, "Level 3", "User Story")).toEqual([
			aReader,
		]);
		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/connection-mappings/4/levels/Level%203/readers",
			{ params: { type: "User Story" } },
		);
	});

	it("adds a type, sending the version the read answered", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await service.addType(4, "Team", "Task", "Team=abc");

		expect(mockedAxios.post).toHaveBeenCalledWith(
			"/connection-mappings/4/levels/Team/types",
			{ type: "Task", version: "Team=abc" },
		);
	});

	it("removes a type, naming the units the admin confirmed", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await service.removeType(4, "Team", "Spike", "Team=abc", [
			{ level: "Team", id: 7 },
		]);

		expect(mockedAxios.post).toHaveBeenCalledWith(
			"/connection-mappings/4/levels/Team/removals",
			{
				type: "Spike",
				version: "Team=abc",
				confirmedUnits: [{ level: "Team", id: 7 }],
			},
		);
	});

	it.each([
		[
			"a level without its unit count",
			{ ...theMapping, levels: [{ level: "Team", types: [] }] },
		],
		[
			"a type without its both-levels flag",
			{
				...theMapping,
				levels: [{ level: "Team", unitCount: 0, types: [{ name: "Story" }] }],
			},
		],
		["a mapping without its version", { ...theMapping, version: undefined }],
	])("refuses %s rather than showing it", async (_, mapping) => {
		mockedAxios.get.mockResolvedValueOnce({ data: mapping });

		await expect(service.getMapping(4)).rejects.toThrow();
	});

	it("refuses a reader without its name", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: [{ level: "Team", id: 7 }],
		});

		await expect(service.getReaders(4, "Team", "Story")).rejects.toThrow();
	});
});
