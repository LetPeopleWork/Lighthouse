import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { LevelService } from "./LevelService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

const theTeamLevel = {
	level: "Team",
	ordinal: 1,
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Task",
	itemPlural: "Tasks",
};

const thePortfolioLevel = {
	level: "Portfolio",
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

	it("renames a level by its key, kept whole in the address, to the four names given", async () => {
		mockedAxios.put.mockResolvedValueOnce({ data: undefined });
		const names = {
			unitSingular: "Squad",
			unitPlural: "Squads",
			itemSingular: "Task",
			itemPlural: "Tasks",
		};

		await levelService.renameLevel("Team/A", names);

		expect(mockedAxios.put).toHaveBeenCalledWith(
			"/levels/Team%2FA/names",
			names,
		);
	});

	it("removes the level above by the key it is stored under", async () => {
		mockedAxios.delete.mockResolvedValueOnce({ data: undefined });

		await levelService.removeLevelAbove();

		expect(mockedAxios.delete).toHaveBeenCalledWith("/levels/Portfolio");
	});

	it("adds the level above back by posting to the levels", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await levelService.addLevelAbove();

		expect(mockedAxios.post).toHaveBeenCalledWith("/levels");
	});
});

const roadmapCrewReadsNoTypes = {
	unitKind: "Team",
	unitId: 7,
	unitName: "Roadmap Crew",
	connectionName: "Jira",
};

const platformTribeReadsNoTypes = {
	unitKind: "Portfolio",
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
		};
		mockedAxios.get.mockResolvedValueOnce({ data: notes });

		expect(await levelService.getUpgradeNotes()).toEqual(notes);
		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/upgrade-notes");
	});

	it("reads a unit whose connection no longer exists with no connection name", async () => {
		const notes = {
			needsItemTypes: [{ ...roadmapCrewReadsNoTypes, connectionName: null }],
			typesOnBothLevels: [],
		};
		mockedAxios.get.mockResolvedValueOnce({ data: notes });

		expect(await levelService.getUpgradeNotes()).toEqual(notes);
	});

	it.each([
		[
			"a unit on a level that is neither Team nor Portfolio",
			{
				needsItemTypes: [{ ...roadmapCrewReadsNoTypes, unitKind: "Programme" }],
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
});
