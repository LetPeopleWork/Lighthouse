import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "./ApiError";
import { BaseApiService } from "./BaseApiService";
import { UnitService } from "./UnitService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

type Deserializers = {
	deserializeTeam: (item: unknown) => unknown;
	deserializePortfolio: (item: unknown) => unknown;
};

describe("UnitService by level", () => {
	let service: UnitService;
	let teamOf: ReturnType<typeof vi.fn>;
	let portfolioOf: ReturnType<typeof vi.fn>;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		service = new UnitService();
		teamOf = vi
			.spyOn(BaseApiService as unknown as Deserializers, "deserializeTeam")
			.mockReturnValue("a leaf unit") as unknown as ReturnType<typeof vi.fn>;
		portfolioOf = vi
			.spyOn(BaseApiService as unknown as Deserializers, "deserializePortfolio")
			.mockReturnValue("an upper unit") as unknown as ReturnType<typeof vi.fn>;
	});

	afterEach(() => {
		vi.restoreAllMocks();
		vi.resetAllMocks();
	});

	it("reads a unit of the Teams level as a leaf unit and any other level as an upper unit", async () => {
		mockedAxios.get.mockResolvedValue({ data: { id: 3 } });

		await expect(service.getUnit(1, 3)).resolves.toBe("a leaf unit");
		expect(portfolioOf).not.toHaveBeenCalled();

		await expect(service.getUnit(2, 3)).resolves.toBe("an upper unit");
		expect(teamOf).toHaveBeenCalledTimes(1);
		expect(portfolioOf).toHaveBeenCalledWith({ id: 3 });
	});

	it("lets every failure other than not-found reach the caller", async () => {
		mockedAxios.get.mockRejectedValueOnce(new ApiError(500, "broken"));
		await expect(service.getUnit(2, 9)).rejects.toMatchObject({ code: 500 });

		mockedAxios.get.mockRejectedValueOnce(new Error("offline"));
		await expect(service.getUnit(2, 9)).rejects.toThrow("offline");
	});

	it("reads the settings of an upper unit with its baseline dates as dates", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: {
				id: 4,
				processBehaviourChartBaselineStartDate: "2026-02-01T00:00:00Z",
				processBehaviourChartBaselineEndDate: null,
			},
		});

		const settings = await service.getUnitSettings(2, 4);

		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/2/units/4/settings");
		expect(settings.processBehaviourChartBaselineStartDate).toEqual(
			new Date("2026-02-01T00:00:00Z"),
		);
		expect(settings.processBehaviourChartBaselineEndDate).toBeNull();
	});

	it("checks a unit's settings against the level it is created on", async () => {
		const settings = { id: 0, name: "Strategy" };
		mockedAxios.post.mockResolvedValueOnce({ data: { isValid: true } });
		mockedAxios.post.mockResolvedValueOnce({ data: false });

		await expect(service.validateUnit(3, settings as never)).resolves.toBe(
			true,
		);
		await expect(service.validateUnit(2, settings as never)).resolves.toBe(
			false,
		);

		expect(mockedAxios.post).toHaveBeenNthCalledWith(
			1,
			"/levels/3/units/validate",
			settings,
		);
		expect(mockedAxios.post).toHaveBeenNthCalledWith(
			2,
			"/levels/2/units/validate",
			settings,
		);
	});
});
