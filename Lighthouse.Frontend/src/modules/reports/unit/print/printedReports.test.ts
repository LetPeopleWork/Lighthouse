import { describe, expect, it } from "vitest";
import type { IMetricsReport } from "../../models/Report";
import { printedReportOf } from "./printedReports";

const reportOn = (ownerLevel: number): IMetricsReport => ({
	id: 5,
	name: "Are we predictable?",
	templateKey: "metrics",
	ownerLevel,
	ownerId: 7,
	createdOn: "2026-10-02",
	concurrencyToken: "1",
	notesInPdf: "NONE",
	metrics: {
		daysBack: 1,
		from: "2026-10-02",
		to: "2026-10-02",
		sections: [
			{ id: "s1", chart: "throughput" },
			{ id: "s2", chart: "a-chart-of-a-later-version" },
			{ id: "s3", chart: "feature-size" },
		],
	},
});

const itemWordsOf = (level: number) => ({
	itemSingular: level === 1 ? "Task" : "Epic",
	itemPlural: level === 1 ? "Tasks" : "Epics",
	childItemPlural: "Work Items",
	hasDefaultSize: false,
	sizedBy: null,
});

describe("The sections of a metrics report on paper", () => {
	it.each([
		["the lowest level", 1, ["Tasks Completed", "the features Size"]],
		["a level above", 2, ["Epics Completed", "Epics Size"]],
	])(
		"are its known charts, in the words of a unit on %s",
		(_where, level, titles) => {
			const report = reportOn(level);

			const sections = printedReportOf(report).sectionsOf(report, {
				getTerm: (key) => `the ${key}`,
				itemWordsOf,
			});

			expect(sections).toEqual([
				{ id: "s1", title: titles[0] },
				{ id: "s3", title: titles[1] },
			]);
		},
	);
});
