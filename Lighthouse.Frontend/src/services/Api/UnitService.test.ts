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

	it("reads the size of a unit from its level and number", async () => {
		const size = { featureCount: 3, threshold: 100, isOverThreshold: false };
		mockedAxios.get.mockResolvedValueOnce({ data: size });

		await expect(service.getUnitSize(3, 7)).resolves.toEqual(size);
		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/3/units/7/size");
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

	it("lists the units of a level and builds each as the model of that level", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: [] });

		const units = await service.listUnits(2);

		expect(mockedAxios.get).toHaveBeenCalledWith("/levels/2/units");
		expect(units).toEqual([]);
	});

	it("refuses an answer to a list that is no list", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: "<html></html>" });

		await expect(service.listUnits(1)).rejects.toThrow();
	});

	it("creates a unit at its level and hands back the saved settings", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: { id: 9, name: "New" } });

		const saved = await service.createUnit(1, { id: 0, name: "New" } as never);

		expect(mockedAxios.post).toHaveBeenCalledWith("/levels/1/units", {
			id: 0,
			name: "New",
		});
		expect(saved.id).toBe(9);
	});

	it("sends a saved list of parent sources as the text the backend reads", async () => {
		const settings = {
			id: 7,
			parentSources: [
				{ kind: "AdditionalField", additionalFieldDefinitionId: 2 },
				{ kind: "TrackerParent" },
			],
		};
		mockedAxios.put.mockResolvedValueOnce({ data: settings });

		await service.saveUnit(1, settings as never);

		// The backend's HTTP test posts this same text; change them together.
		const sentBody = JSON.stringify(mockedAxios.put.mock.calls[0][1]);
		expect(sentBody).toContain(
			'"parentSources":[{"kind":"AdditionalField","additionalFieldDefinitionId":2},{"kind":"TrackerParent"}]',
		);
	});
});
