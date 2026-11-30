import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { SettingsService } from "./SettingsService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

describe("SettingsService", () => {
	let settingsService: SettingsService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		settingsService = new SettingsService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	// Epic 5375 — who owns the order. The read is what every feature list asks to name its position
	// column; the write is the switch itself.
	it.each(["ManualOrder", "SourceOrder"] as const)(
		"should read %s back as who owns the order",
		async (policy) => {
			mockedAxios.get.mockResolvedValueOnce({ data: { policy } });

			expect(await settingsService.getFeatureOrdering()).toBe(policy);
			expect(mockedAxios.get).toHaveBeenCalledWith(
				"/appsettings/FeatureOrdering",
			);
		},
	);

	it("should reject an ordering the client does not know", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: { policy: "WhateverOrder" },
		});

		await expect(settingsService.getFeatureOrdering()).rejects.toThrow();
	});

	it.each(["ManualOrder", "SourceOrder"] as const)(
		"should hand the order to %s",
		async (policy) => {
			mockedAxios.put.mockResolvedValueOnce({});

			await settingsService.updateFeatureOrdering(policy);

			expect(mockedAxios.put).toHaveBeenCalledWith(
				"/appsettings/FeatureOrdering",
				{ policy },
			);
		},
	);

	it("should read the data freshness of each level", async () => {
		const levels = [
			{ levelId: "Team", maxAgeMinutes: 240 },
			{ levelId: "Portfolio", maxAgeMinutes: 150 },
		];
		mockedAxios.get.mockResolvedValueOnce({ data: levels });

		expect(await settingsService.getDataFreshness()).toEqual(levels);
		expect(mockedAxios.get).toHaveBeenCalledWith("/appsettings/DataFreshness");
	});

	it("should reject a data freshness without its minutes", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: [{ levelId: "Team" }] });

		await expect(settingsService.getDataFreshness()).rejects.toThrow();
	});

	it("should send one level's data freshness", async () => {
		mockedAxios.put.mockResolvedValueOnce({});

		await settingsService.updateDataFreshness({
			levelId: "Team",
			maxAgeMinutes: 90,
		});

		expect(mockedAxios.put).toHaveBeenCalledWith("/appsettings/DataFreshness", {
			levelId: "Team",
			maxAgeMinutes: 90,
		});
	});
});
