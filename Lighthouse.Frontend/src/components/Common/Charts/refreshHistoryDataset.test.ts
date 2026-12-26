import { describe, expect, it } from "vitest";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";
import { refreshHistoryDataset } from "./refreshHistoryDataset";

const aRun = (
	executedAt: string,
	durationMs: number,
	skipped?: boolean,
): RefreshLog => ({
	id: 1,
	type: "Forecast",
	level: 2,
	entityId: 7,
	entityName: "Payments Platform",
	itemCount: 412,
	durationMs,
	executedAt,
	success: true,
	cancelled: false,
	...(skipped === undefined ? {} : { skipped }),
});

describe("the points of the refresh history chart", () => {
	it("run from the oldest run to the newest, with a gap in the duration at a skipped run that keeps its items", () => {
		const points = refreshHistoryDataset([
			aRun("2026-10-23T06:00:00Z", 900, true),
			aRun("2026-10-21T06:00:00Z", 240100, false),
			aRun("2026-10-22T06:00:00Z", 2000),
		]);

		expect(points.map((point) => point.durationS)).toEqual([240.1, 2, null]);
		expect(points.map((point) => point.itemCount)).toEqual([412, 412, 412]);
	});
});
