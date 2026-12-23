import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { LevelService } from "./LevelService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

const theTeamLevel = {
	level: 1,
	ordinal: 1,
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Task",
	itemPlural: "Tasks",
};

const thePortfolioLevel = {
	level: 2,
	ordinal: 2,
	unitSingular: "Portfolio",
	unitPlural: "Portfolios",
	itemSingular: "Feature",
	itemPlural: "Features",
};

describe("LevelService", () => {
	let levelService: LevelService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		levelService = new LevelService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it("reads the levels in their order with the words the organisation gave them", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: [theTeamLevel, thePortfolioLevel],
		});

		expect(await levelService.getLevels()).toEqual([
			theTeamLevel,
			thePortfolioLevel,
		]);
		expect(mockedAxios.get).toHaveBeenCalledWith("/levels");
	});

	it.each([
		["a level number below 1", { ...theTeamLevel, ordinal: 0 }],
		["a level number that is not whole", { ...theTeamLevel, ordinal: 1.5 }],
		[
			"a level without its plural unit word",
			{ ...theTeamLevel, unitPlural: undefined },
		],
	])("refuses %s rather than showing it", async (_, level) => {
		mockedAxios.get.mockResolvedValueOnce({ data: [level] });

		await expect(levelService.getLevels()).rejects.toThrow(
			"Received an unexpected response from the server.",
		);
	});

	it("renames a level by its number in the address, to the four names given", async () => {
		mockedAxios.put.mockResolvedValueOnce({ data: undefined });
		const names = {
			unitSingular: "Squad",
			unitPlural: "Squads",
			itemSingular: "Task",
			itemPlural: "Tasks",
		};

		await levelService.renameLevel(1, names);

		expect(mockedAxios.put).toHaveBeenCalledWith("/levels/1/names", names);
	});

	it("removes the level above by its number", async () => {
		mockedAxios.delete.mockResolvedValueOnce({ data: undefined });

		await levelService.removeLevelAbove();

		expect(mockedAxios.delete).toHaveBeenCalledWith("/levels/2");
	});

	it("adds a named level on top by posting the four names and no level below it", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });
		const names = {
			unitSingular: "Program",
			unitPlural: "Programs",
			itemSingular: "Change",
			itemPlural: "Changes",
		};

		await levelService.addLevelOnTop(names);

		expect(mockedAxios.post).toHaveBeenCalledWith("/levels", names);
	});

	it("refreshes every level with one request", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await levelService.refreshEveryLevel();

		expect(mockedAxios.post).toHaveBeenCalledExactlyOnceWith("/levels/refresh");
	});
});

const roadmapCrewReadsNoTypes = {
	level: 1,
	unitId: 7,
	unitName: "Roadmap Crew",
	connectionName: "Jira",
};

const platformTribeReadsNoTypes = {
	level: 2,
	unitId: 12,
	unitName: "Platform Tribe",
	connectionName: "Jira",
};

const epicOnBothLevels = {
	connectionId: 3,
	connectionName: "Jira",
	type: "Epic",
};

describe("LevelService upgrade notes", () => {
	let levelService: LevelService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		levelService = new LevelService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it("reads the upgrade notes of both kinds with every field of each line", async () => {
		const notes = {
			needsItemTypes: [roadmapCrewReadsNoTypes, platformTribeReadsNoTypes],
			typesOnBothLevels: [epicOnBothLevels],
			movedItems: [
				{
					referenceId: "CHK-1",
					itemName: "One-click checkout",
					lostByName: "Growth",
					holderName: "Payments",
					leftDeliveries: ["Spring release"],
				},
			],
		};
		mockedAxios.get.mockResolvedValueOnce({ data: notes });

		expect(await levelService.getUpgradeNotes()).toEqual(notes);
		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/upgrade-notes");
	});

	it("reads a unit whose connection no longer exists with no connection name", async () => {
		const notes = {
			needsItemTypes: [{ ...roadmapCrewReadsNoTypes, connectionName: null }],
			typesOnBothLevels: [],
			movedItems: [],
		};
		mockedAxios.get.mockResolvedValueOnce({ data: notes });

		expect(await levelService.getUpgradeNotes()).toEqual(notes);
	});

	it.each([
		[
			"a unit on a level that is neither 1 nor 2",
			{
				needsItemTypes: [{ ...roadmapCrewReadsNoTypes, level: 3 }],
				typesOnBothLevels: [],
			},
		],
		[
			"a type line without its connection",
			{
				needsItemTypes: [],
				typesOnBothLevels: [{ ...epicOnBothLevels, connectionId: undefined }],
			},
		],
	])(
		"refuses upgrade notes with %s rather than showing them",
		async (_, notes) => {
			mockedAxios.get.mockResolvedValueOnce({ data: notes });

			await expect(levelService.getUpgradeNotes()).rejects.toThrow(
				"Received an unexpected response from the server.",
			);
		},
	);

	it("dismisses a type line by its connection and type", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await levelService.dismissTypeOnBothLevels(3, "Epic");

		expect(mockedAxios.post).toHaveBeenCalledWith(
			"/levels/upgrade-notes/dismissals",
			{ connectionId: 3, type: "Epic" },
		);
	});

	it("reads which connections map each level, by the level's number", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: [
				{ level: 1, mappedOn: ["Jira prod"] },
				{ level: 2, mappedOn: [] },
			],
		});

		expect(await levelService.getLevelsMappedOn()).toEqual([
			{ level: 1, mappedOn: ["Jira prod"] },
			{ level: 2, mappedOn: [] },
		]);
		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/mapped-on");
	});

	it("refuses an answer of mapped levels that is not a list of levels with names", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: [{ level: 1 }] });

		await expect(levelService.getLevelsMappedOn()).rejects.toThrow();
	});
});
