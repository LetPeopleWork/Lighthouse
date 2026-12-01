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
});
