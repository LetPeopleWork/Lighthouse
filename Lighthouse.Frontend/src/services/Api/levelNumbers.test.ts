import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ConnectionMappingService } from "./ConnectionMappingService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

const SERVICE_UNEXPECTED_ANSWER =
	"Received an unexpected response from the server.";

// The services are called through a loose view, so the same words hold whichever type a level has.
const call = (service: object, method: string, ...args: unknown[]) =>
	(service as unknown as Record<string, (...a: unknown[]) => Promise<unknown>>)[
		method
	](...args);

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

const reads = [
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
});
