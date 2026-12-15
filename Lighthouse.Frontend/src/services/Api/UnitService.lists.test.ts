import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../../models/Mapping/UnitLevel";
import { BaseApiService } from "./BaseApiService";
import { UnitService } from "./UnitService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

type Deserializers = {
	deserializeTeam: (item: unknown) => unknown;
	deserializePortfolio: (item: unknown) => unknown;
};

describe("UnitService lists", () => {
	let service: UnitService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		service = new UnitService();
	});

	afterEach(() => {
		vi.restoreAllMocks();
		vi.resetAllMocks();
	});

	it("lists the leaf units of the Teams level and leaves out an element that is no leaf unit", async () => {
		mockedAxios.get.mockResolvedValue({
			data: [{ id: 1 }, { id: 2 }, { id: 3 }],
		});
		vi.spyOn(
			BaseApiService as unknown as Deserializers,
			"deserializeTeam",
		).mockImplementation((item) =>
			(item as { id: number }).id === 2
				? null
				: `leaf ${(item as { id: number }).id}`,
		);

		await expect(service.listUnits(TEAM_LEVEL)).resolves.toEqual([
			"leaf 1",
			"leaf 3",
		]);
	});

	it("lists every element of an upper level as an upper unit", async () => {
		mockedAxios.get.mockResolvedValue({ data: [{ id: 7 }, { id: 8 }] });
		vi.spyOn(
			BaseApiService as unknown as Deserializers,
			"deserializePortfolio",
		).mockImplementation((item) => `upper ${(item as { id: number }).id}`);

		await expect(
			service.listUnits(LEVEL_ABOVE_THE_LEAF_UNITS),
		).resolves.toEqual(["upper 7", "upper 8"]);
	});
});
