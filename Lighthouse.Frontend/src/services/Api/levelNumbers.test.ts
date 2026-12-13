import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ConnectionMappingService } from "./ConnectionMappingService";
import { LevelService } from "./LevelService";
import { SettingsService } from "./SettingsService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

const SERVICE_UNEXPECTED_ANSWER =
	"Received an unexpected response from the server.";

// The services are called through a loose view, so the same words hold whichever type a level has.
const call = (service: object, method: string, ...args: unknown[]) =>
	(service as unknown as Record<string, (...a: unknown[]) => Promise<unknown>>)[
		method
	](...args);

const names = {
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Task",
	itemPlural: "Tasks",
};

const aLevel = (level: unknown, ordinal: number) => ({
	level,
	ordinal,
	...names,
});

const aMapping = (teamLevel: unknown, portfolioLevel: unknown) => ({
	connectionId: 4,
	usesItemTypes: true,
	version: "v1",
	levels: [
		{
			level: teamLevel,
			unitCount: 2,
			types: [{ name: "Story", onBothLevels: false }],
		},
		{
			level: portfolioLevel,
			unitCount: 1,
			types: [{ name: "Epic", onBothLevels: false }],
		},
	],
});

const aCopyPreview = (teamLevel: unknown, portfolioLevel: unknown) => ({
	targetConnectionId: 4,
	sourceConnectionId: 5,
	targetVersion: "t1",
	sourceVersion: "s1",
	levels: aMapping(teamLevel, portfolioLevel).levels,
	removed: [{ level: teamLevel, type: "Spike" }],
	stopReading: [{ level: teamLevel, id: 7, name: "Team A", types: ["Spike"] }],
	leftWithNone: [{ level: portfolioLevel, id: 9, name: "Platform" }],
	alreadyTheSame: false,
});

const someUpgradeNotes = (level: unknown) => ({
	needsItemTypes: [
		{ level, unitId: 7, unitName: "Roadmap Crew", connectionName: "Jira" },
	],
	typesOnBothLevels: [
		{ connectionId: 3, connectionName: "Jira", type: "Epic" },
	],
	movedItems: [],
});

const someFreshness = (first: unknown, second: unknown) => [
	{ levelId: first, maxAgeMinutes: 240 },
	{ levelId: second, maxAgeMinutes: 150 },
];

const reads = [
	{
		what: "the levels",
		read: () => call(new LevelService(), "getLevels"),
		withNumbers: [aLevel(1, 1), aLevel(2, 2)],
		withWords: [aLevel("Team", 1), aLevel("Portfolio", 2)],
	},
	{
		what: "a connection's mapping",
		read: () => call(new ConnectionMappingService(), "getMapping", 4),
		withNumbers: aMapping(1, 2),
		withWords: aMapping("Team", "Portfolio"),
	},
	{
		what: "what copying a mapping would change",
		read: () => call(new ConnectionMappingService(), "getCopyPreview", 4, 5),
		withNumbers: aCopyPreview(1, 2),
		withWords: aCopyPreview("Team", "Portfolio"),
	},
	{
		what: "the upgrade notes",
		read: () => call(new LevelService(), "getUpgradeNotes"),
		withNumbers: someUpgradeNotes(1),
		withWords: someUpgradeNotes("Team"),
	},
	{
		what: "the data freshness of the levels",
		read: () => call(new SettingsService(), "getDataFreshness"),
		withNumbers: someFreshness(1, 2),
		withWords: someFreshness("Team", "Portfolio"),
	},
];

describe("Level numbers on the wire", () => {
	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it.each(reads)(
		"reads $what when its levels are named by number",
		async ({ read, withNumbers }) => {
			mockedAxios.get.mockResolvedValueOnce({ data: withNumbers });

			expect(await read()).toEqual(withNumbers);
		},
	);

	it.each(reads)(
		"refuses $what when a level is named by a word",
		async ({ read, withWords }) => {
			mockedAxios.get.mockResolvedValueOnce({ data: withWords });

			await expect(read()).rejects.toThrow(SERVICE_UNEXPECTED_ANSWER);
		},
	);

	it("removes level 2 at the address of its number", async () => {
		mockedAxios.delete.mockResolvedValueOnce({ data: undefined });

		await new LevelService().removeLevelAbove();

		expect(mockedAxios.delete).toHaveBeenCalledWith("/levels/2");
	});
});
