import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ConnectionMappingService } from "./ConnectionMappingService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

describe("ConnectionMappingService", () => {
	let service: ConnectionMappingService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		service = new ConnectionMappingService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it("reads what copying another connection's mapping would change, asking for the source as a query on the target's route", async () => {
		const preview = {
			targetConnectionId: 4,
			sourceConnectionId: 9,
			targetVersion: "t1",
			sourceVersion: "s1",
			levels: [
				{
					level: 1,
					unitCount: 2,
					types: [{ name: "Story", onBothLevels: true }],
				},
			],
			removed: [{ level: 1, type: "Spike" }],
			stopReading: [{ level: 1, id: 7, name: "Squad A", types: ["Spike"] }],
			leftWithNone: [],
			alreadyTheSame: false,
		};
		mockedAxios.get.mockResolvedValueOnce({ data: preview });

		expect(await service.getCopyPreview(4, 9)).toEqual(preview);
		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/connection-mappings/4/copy-preview",
			{ params: { from: 9 } },
		);
	});

	it("refuses a copy preview without its versions", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: { removed: [] } });

		await expect(service.getCopyPreview(4, 9)).rejects.toThrow();
	});

	it("copies a mapping, sending the source, both versions the preview answered and the confirmed units", async () => {
		mockedAxios.post.mockResolvedValueOnce({ data: undefined });

		await service.copyMapping(4, 9, "t1", "s1", [{ level: 1, id: 7 }]);

		expect(mockedAxios.post).toHaveBeenCalledWith(
			"/connection-mappings/4/copies",
			{
				from: 9,
				targetVersion: "t1",
				sourceVersion: "s1",
				confirmedUnits: [{ level: 1, id: 7 }],
			},
		);
	});

	it("fails a copy the server refused", async () => {
		mockedAxios.post.mockRejectedValueOnce(new Error("refused"));

		await expect(service.copyMapping(4, 9, "t", "s", [])).rejects.toThrow();
	});
});
