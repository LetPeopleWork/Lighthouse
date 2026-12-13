import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "./ApiError";
import { UnitService } from "./UnitService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

describe("UnitService", () => {
	let service: UnitService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		service = new UnitService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it("reads the settings of a leaf unit from its level and number, with dates as dates", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: {
				id: 7,
				name: "A",
				throughputHistoryStartDate: "2026-01-01T00:00:00Z",
				throughputHistoryEndDate: "2026-01-31T00:00:00Z",
				processBehaviourChartBaselineStartDate: null,
			},
		});

		const settings = await service.getUnitSettings(1, 7);

		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/1/units/7/settings");
		expect(settings.throughputHistoryStartDate).toEqual(
			new Date("2026-01-01T00:00:00Z"),
		);
		expect(settings.processBehaviourChartBaselineStartDate).toBeNull();
	});

	it("answers nothing for a unit the server does not know", async () => {
		mockedAxios.get.mockRejectedValueOnce(new ApiError(404, "not found"));

		await expect(service.getUnit(2, 9)).resolves.toBeNull();
		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/2/units/9");
	});

	it("saves, refreshes and deletes through the unit's own address", async () => {
		mockedAxios.put.mockResolvedValueOnce({ data: { id: 7 } });
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });
		mockedAxios.delete.mockResolvedValueOnce({ data: undefined });

		await service.saveUnit(2, { id: 7 } as never);
		await service.refreshUnit(2, 7);
		await service.deleteUnit(1, 7);

		expect(mockedAxios.put).toHaveBeenCalledWith("/levels/2/units/7", {
			id: 7,
		});
		expect(mockedAxios.post).toHaveBeenCalledWith("/levels/2/units/7/refresh");
		expect(mockedAxios.delete).toHaveBeenCalledWith("/levels/1/units/7");
	});
});
