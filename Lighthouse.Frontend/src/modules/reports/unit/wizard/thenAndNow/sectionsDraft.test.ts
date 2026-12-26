import { describe, expect, it } from "vitest";
import { anOfferedMetric } from "../../../../../tests/ReportsTestKit";
import type { IReportTemplates, ReportMetricKey } from "../../../models/Report";
import {
	offeredMetricsOf,
	type SectionsDraft,
	withMetricTicked,
} from "./sectionsDraft";

const templates: IReportTemplates = {
	today: "2026-10-02",
	earliestStart: null,
	minimumLengthDays: 14,
	templates: [
		{ templateKey: "then-and-now", metrics: [anOfferedMetric("cycle-time")] },
	],
};

describe("offeredMetricsOf", () => {
	it("reads the metrics of Then & Now, not of the first Type listed", () => {
		const withAnotherTypeFirst = {
			...templates,
			templates: [
				{ templateKey: "another-type", metrics: [{ key: "throughput" }] },
				...templates.templates,
			],
		} as unknown as IReportTemplates;

		expect(offeredMetricsOf(withAnotherTypeFirst)).toEqual(["cycle-time"]);
	});

	it("leaves out a metric this version has no panel for", () => {
		const later = "a-later-metric" as ReportMetricKey;
		const offered = [
			{ key: later, numbers: [], startingNumbers: [] },
			anOfferedMetric("wip"),
		];

		expect(
			offeredMetricsOf({
				...templates,
				templates: [{ templateKey: "then-and-now", metrics: offered }],
			}),
		).toEqual(["wip"]);
	});

	it("offers nothing when the server offers no Then & Now", () => {
		expect(offeredMetricsOf({ ...templates, templates: [] })).toEqual([]);
	});
});

describe("withMetricTicked", () => {
	it.each<[string, ReportMetricKey, boolean, ReportMetricKey[]]>([
		[
			"drops an unticked one and keeps the others",
			"wip",
			false,
			["throughput"],
		],
		["adds a ticked one", "arrivals", true, ["throughput", "wip", "arrivals"]],
	])("%s", (_, key, ticked, expected) => {
		const draft: SectionsDraft = {
			shownMetricKeys: ["throughput", "wip"],
			sections: null,
		};

		expect(
			withMetricTicked(draft, templates, key, ticked).shownMetricKeys,
		).toEqual(expected);
	});
});
