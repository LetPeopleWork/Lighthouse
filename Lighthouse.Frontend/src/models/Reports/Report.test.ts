import { describe, expect, it } from "vitest";
import {
	ReportListSchema,
	ReportSchema,
	ReportTemplatesSchema,
} from "./Report";

const aListWithOwnerLevel = (ownerLevel: unknown) => ({
	reports: [
		{
			id: 42,
			name: "Then & Now — engagement start",
			templateKey: "then-and-now",
			ownerKind: "Portfolio",
			ownerLevel,
			ownerId: 3,
			createdOn: "2026-08-01",
		},
	],
	creationBlockedByCap: false,
	communityCap: 2,
});

const aReportWhoseThenIsADash = (absentReason: string) => ({
	id: 42,
	name: "Then & Now — engagement start",
	templateKey: "then-and-now",
	ownerKind: "Team",
	ownerLevel: 1,
	ownerId: 1,
	createdOn: "2026-08-01",
	concurrencyToken: "token-1",
	shownMetricKeys: ["cycle-time"],
	thenAndNow: {
		thenWindow: { start: "2026-05-03", end: "2026-07-31", lengthDays: 90 },
		nowWindow: { start: "2026-07-05", end: "2026-10-02", lengthDays: 90 },
		thenRebuildable: true,
		metrics: {
			"cycle-time": {
				atThen: { p85: { value: null, sampleSize: null, absentReason } },
				atNow: { p85: { value: 12, sampleSize: 41, absentReason: null } },
			},
		},
	},
});

describe("the report schemas", () => {
	it("read the owner by its level and number, and nothing of its kind", () => {
		const read = ReportListSchema.parse(aListWithOwnerLevel(3)).reports[0];

		expect(read.ownerLevel).toBe(3);
		expect(read.ownerId).toBe(3);
		expect(read).not.toHaveProperty("ownerKind");
	});

	it("refuse a listed report that does not name its owner's level", () => {
		expect(
			ReportListSchema.safeParse(aListWithOwnerLevel(undefined)).success,
		).toBe(false);
	});

	it("read a value absent because nothing finished", () => {
		expect(
			ReportSchema.parse(aReportWhoseThenIsADash("no-finished-items"))
				.thenAndNow.metrics["cycle-time"]?.atThen.p85?.absentReason,
		).toBe("no-finished-items");
	});

	// A report frozen by a later version may give a reason this one has no words for; the rest of it must still read.
	it.each(["too-few-points", "no-process", "a-reason-from-a-later-version"])(
		"read a value absent because of %j, a reason this version does not know, as absent for an unknown reason",
		(absentReason) => {
			expect(
				ReportSchema.parse(aReportWhoseThenIsADash(absentReason)).thenAndNow
					.metrics["cycle-time"]?.atThen.p85,
			).toEqual({ value: null, sampleSize: null, absentReason: "unknown" });
		},
	);

	// A report counts nothing beyond Then's limits, so the read keeps no such member.
	it("keep nothing a payload says about Then's limits", () => {
		const sent = aReportWhoseThenIsADash("no-finished-items");
		const withLimits = {
			...sent,
			thenAndNow: {
				...sent.thenAndNow,
				metrics: {
					"cycle-time": {
						...sent.thenAndNow.metrics["cycle-time"],
						beyondThenLimits: {
							above: { value: 2, sampleSize: 41, absentReason: null },
							below: { value: 0, sampleSize: 41, absentReason: null },
						},
					},
				},
			},
		};

		expect(
			ReportSchema.parse(withLimits).thenAndNow.metrics["cycle-time"],
		).not.toHaveProperty("beyondThenLimits");
	});

	it("read a side of daily values as its average, median, min and max", () => {
		const daily = (value: number) => ({
			value,
			sampleSize: 90,
			absentReason: null,
		});
		const sent = aReportWhoseThenIsADash("no-finished-items");
		const withWip = {
			...sent,
			thenAndNow: {
				...sent.thenAndNow,
				metrics: {
					wip: {
						atThen: {
							average: daily(8.62),
							median: daily(9),
							min: daily(6),
							max: daily(12),
						},
						atNow: {
							average: daily(7),
							median: daily(7),
							min: daily(5),
							max: daily(9),
						},
					},
				},
			},
		};

		expect(ReportSchema.parse(withWip).thenAndNow.metrics.wip?.atThen).toEqual({
			average: daily(8.62),
			median: daily(9),
			min: daily(6),
			max: daily(12),
		});
	});

	it("refuses report types whose metric is named by anything but a key", () => {
		expect(
			ReportTemplatesSchema.safeParse({
				today: "2026-10-02",
				earliestStart: null,
				minimumLengthDays: 14,
				templates: [{ templateKey: "then-and-now", metrics: [{ key: 5 }] }],
			}).success,
		).toBe(false);
	});
});

describe("the report schema and the Cycle Time 95th", () => {
	// A report frozen before the 95th was captured sends none for Then; one frozen after sends it on both sides.
	it("reads a 95th on either side, and none where Then never captured it", () => {
		const base = aReportWhoseThenIsADash("no-finished-items");
		const value = (days: number) => ({
			value: days,
			sampleSize: 41,
			absentReason: null,
		});
		const sent = {
			...base,
			thenAndNow: {
				...base.thenAndNow,
				metrics: {
					"cycle-time": {
						atThen: { p85: value(21) },
						atNow: { p85: value(12), p95: value(19) },
					},
				},
			},
		};

		const cycleTime = ReportSchema.parse(sent).thenAndNow.metrics["cycle-time"];

		expect(cycleTime?.atNow.p95).toEqual(value(19));
		expect(cycleTime?.atThen).not.toHaveProperty("p95");
	});
});
