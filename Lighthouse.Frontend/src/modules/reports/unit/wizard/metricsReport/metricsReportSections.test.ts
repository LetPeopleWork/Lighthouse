import { describe, expect, it } from "vitest";
import type { IReportTemplates } from "../../../models/Report";
import { sectionsStepOf } from "../sections/sectionsStepOf";
import {
	type MetricsReportDraft,
	metricsReportDraftOf,
	newMetricsReportDraft,
} from "./metricsReportDraft";
import { metricsReportSections } from "./metricsReportSections";

const OF_A_LATER_VERSION = "a-chart-of-a-later-version";

const templates: IReportTemplates = {
	today: "2026-10-02",
	earliestStart: null,
	minimumLengthDays: 14,
	templates: [
		{
			templateKey: "metrics",
			metrics: [],
			charts: [
				{ key: OF_A_LATER_VERSION, settings: [] },
				{ key: "load-balance-matrix", settings: [] },
			],
		},
	],
};
const context = { templates, getTerm: (key: string) => key };

const aStoredReportOf = (...charts: string[]): MetricsReportDraft =>
	metricsReportDraftOf({
		templateKey: "metrics",
		id: 5,
		name: "Flow review",
		ownerLevel: 1,
		ownerId: 7,
		createdOn: "2026-09-01",
		concurrencyToken: "token-1",
		notesInPdf: "NONE",
		metrics: {
			daysBack: 45,
			from: "2026-08-19",
			to: "2026-10-02",
			sections: charts.map((chart, place) => ({ id: `s${place + 1}`, chart })),
		},
	});

describe("a chart only a later version can draw", () => {
	it("is not offered for a metrics report", () => {
		const offered = metricsReportSections.offered(
			newMetricsReportDraft(),
			context,
		);

		expect(offered.map(({ name }) => name)).toEqual(["Load Balance Matrix"]);
	});

	it("is not listed for a report that holds it", () => {
		const listed = metricsReportSections.inReport(
			aStoredReportOf(OF_A_LATER_VERSION, "load-balance-matrix"),
			context,
		);

		expect(listed).toEqual([
			{ id: "s2", key: "load-balance-matrix", name: "Load Balance Matrix" },
		]);
	});
});

describe("a metrics report of which no chart can be listed", () => {
	const step = sectionsStepOf(metricsReportSections);
	const nothingListed = aStoredReportOf(OF_A_LATER_VERSION);

	it.each<[string, boolean, MetricsReportDraft]>([
		["renamed", true, { ...nothingListed, name: "Renamed" }],
		["given other days", false, { ...nothingListed, daysBack: "30" }],
	])("can be saved when it was %s: %j", (_, expected, draft) => {
		expect(step.isComplete(draft, templates)).toBe(expected);
	});
});

it.each([
	["every list has a count the server takes", [10, 500], true],
	["one of them has a count it refuses", [10, 0], false],
])("whether a report may be saved where %s", (_what, counts, isComplete) => {
	const draft: MetricsReportDraft = {
		...newMetricsReportDraft(),
		sections: counts.map((first, place) => ({
			id: `s${place}`,
			chart: "throughput",
			list: { columns: ["name"], orderBy: "name", descending: false, first },
		})),
	};

	expect(metricsReportSections.isComplete?.(draft, context)).toBe(isComplete);
});

it("names two copies that differ in their list alone apart in the step", () => {
	const list = {
		columns: ["name"],
		orderBy: "name",
		descending: false,
		first: 5,
	};
	const draft: MetricsReportDraft = {
		...newMetricsReportDraft(),
		sections: [
			{ id: "s1", chart: "throughput" },
			{ id: "s2", chart: "throughput", showChart: false, list },
		],
	};

	const names = metricsReportSections
		.inReport(draft, context)
		.map(({ name }) => name);

	expect(names[1]).toMatch(/\(list\)$/);
	expect(names[0]).not.toBe(names[1]);
});
