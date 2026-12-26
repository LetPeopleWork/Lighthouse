import { describe, expect, it } from "vitest";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";
import {
	asSeconds,
	lastRunText,
	overviewFiguresFor,
	unitAveragesFor,
	unitFiguresFor,
} from "./refreshHistoryFigures";

const aRun = (more: Partial<RefreshLog> = {}): RefreshLog => ({
	id: 1,
	type: "Forecast",
	level: 2,
	entityId: 7,
	entityName: "Payments Platform",
	itemCount: 412,
	durationMs: 500,
	executedAt: "2026-10-23T06:00:00Z",
	success: true,
	cancelled: false,
	...more,
});

const aCancelledRun = () => aRun({ success: false, cancelled: true });

const theLastRunAt = "2026-10-23T07:15:02Z";

// Three forecasts that computed (240.10 s, 268.20 s, 305.90 s) and five that were skipped after them. The
// latest one is not the last in the list.
const aQuietMorning = () => [
	aRun({ executedAt: "2026-10-21T06:00:00Z", durationMs: 240100 }),
	aRun({ executedAt: "2026-10-22T06:00:00Z", durationMs: 268200 }),
	aRun({ executedAt: "2026-10-23T06:00:00Z", durationMs: 305900 }),
	aRun({ executedAt: theLastRunAt, durationMs: 1500, skipped: true }),
	...["06:15:01", "06:30:02", "06:45:01", "07:00:03"].map((time) =>
		aRun({
			executedAt: `2026-10-23T${time}Z`,
			durationMs: 900,
			skipped: true,
		}),
	),
];

describe("the success rate of a unit", () => {
	it("does not count a cancelled refresh against it", () => {
		expect(unitFiguresFor([aRun(), aRun(), aCancelledRun()])).toMatchObject({
			runs: 3,
			cancelled: 1,
			successRate: 100,
		});
	});

	it("counts a refresh that failed on its own against it", () => {
		expect(
			unitFiguresFor([aRun(), aRun(), aRun({ success: false })]),
		).toMatchObject({ cancelled: 0, successRate: 67 });
	});

	it("is zero rather than not a number when every run was cancelled", () => {
		expect(unitFiguresFor([aCancelledRun(), aCancelledRun()]).successRate).toBe(
			0,
		);
	});
});

describe("the items and durations of a unit", () => {
	it("averages the items of all its runs, to a whole number", () => {
		expect(
			unitFiguresFor([aRun({ itemCount: 10 }), aRun({ itemCount: 13 })])
				.averageItems,
		).toBe(12);
	});

	it("takes the durations from the runs that computed", () => {
		expect(unitFiguresFor(aQuietMorning())).toMatchObject({
			averageSeconds: 271.4,
			shortestSeconds: 240.1,
			longestSeconds: 305.9,
		});
	});

	it("has no durations, shown as a dash, when every run was skipped", () => {
		const figures = unitFiguresFor([
			aRun({ skipped: true }),
			aRun({ skipped: true }),
		]);

		expect(figures).toMatchObject({
			averageSeconds: null,
			shortestSeconds: null,
			longestSeconds: null,
		});
		expect(asSeconds(figures.averageSeconds)).toBe("—");
		expect(asSeconds(271.4)).toBe("271.40 s");
	});
});

describe("skipped runs of a unit", () => {
	it("are counted, and still count as runs that succeeded", () => {
		expect(unitFiguresFor(aQuietMorning())).toMatchObject({
			runs: 8,
			skipped: 5,
			successRate: 100,
		});
	});

	it("are named on the last run, which is the latest by time", () => {
		const { lastRun } = unitFiguresFor(aQuietMorning());

		expect(lastRun).toEqual({ executedAt: theLastRunAt, skipped: true });
		expect(lastRunText({ executedAt: theLastRunAt, skipped: true })).toBe(
			`${new Date(theLastRunAt).toLocaleString()} · skipped (nothing changed)`,
		);
	});

	it("are not claimed for runs of a server too old to say, which count as computed", () => {
		const figures = unitFiguresFor([
			aRun({ executedAt: "2026-10-21T06:00:00Z", durationMs: 240100 }),
			aRun({ executedAt: theLastRunAt, durationMs: 2000 }),
		]);

		expect(figures).toMatchObject({ skipped: 0, averageSeconds: 121.05 });
		expect(figures.lastRun).toEqual({
			executedAt: theLastRunAt,
			skipped: false,
		});
		expect(lastRunText({ executedAt: theLastRunAt, skipped: false })).toBe(
			new Date(theLastRunAt).toLocaleString(),
		);
	});
});

describe("records whose links name more than one parent", () => {
	it("shows the worst single refresh, placed apart from not placed, never a total", () => {
		expect(
			unitFiguresFor([
				aRun({
					recordsPlacedFromLinksNamingMoreThanOneParent: 41,
					recordsWhoseLinksNamedMoreThanOneParent: 1,
				}),
				aRun({
					recordsPlacedFromLinksNamingMoreThanOneParent: 30,
					recordsWhoseLinksNamedMoreThanOneParent: 2,
				}),
			]),
		).toMatchObject({
			mostPlacedFromSeveralParents: 41,
			mostNotPlacedForSeveralParents: 2,
		});
	});

	it("reads a refresh recorded before the split as not placed", () => {
		expect(
			unitFiguresFor([aRun({ recordsWhoseLinksNamedMoreThanOneParent: 4 })]),
		).toMatchObject({
			mostPlacedFromSeveralParents: 0,
			mostNotPlacedForSeveralParents: 4,
		});
	});

	it("reads none from a backend too old to send either count", () => {
		expect(unitFiguresFor([aRun(), aRun()])).toMatchObject({
			mostPlacedFromSeveralParents: 0,
			mostNotPlacedForSeveralParents: 0,
		});
	});
});

describe("the figures of the overview", () => {
	it("totals the items of all runs, and takes the durations from the runs that computed", () => {
		const refreshes = [
			...aQuietMorning(),
			aRun({ type: "Team", itemCount: 71, durationMs: 16448 }),
			aRun({ type: "Team", itemCount: 71, durationMs: 17552 }),
		];

		// 240.10 + 268.20 + 305.90 + 16.448 + 17.552 = 848.20 s over five runs.
		expect(overviewFiguresFor(refreshes)).toEqual({
			totalItems: 3438,
			averageSeconds: 169.64,
			longestSeconds: 305.9,
		});
	});

	it("averages a unit's duration over its runs that computed", () => {
		expect(unitAveragesFor(aQuietMorning())).toEqual({
			averageItems: 412,
			averageSeconds: 271.4,
		});
	});

	it("gives a unit whose every run was skipped no average duration, rather than zero", () => {
		expect(
			unitAveragesFor([aRun({ skipped: true }), aRun({ skipped: true })]),
		).toEqual({ averageItems: 412, averageSeconds: null });
	});
});
