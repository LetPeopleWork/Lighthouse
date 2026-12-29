import { describe, expect, it } from "vitest";
import {
	A_LATER_METRIC,
	anOfferedMetric,
} from "../../../../../tests/ReportsTestKit";
import type { IReportTemplates, ReportMetricKey } from "../../../models/Report";
import { everyShownMetricHasANumber, offeredNumbersOf } from "./metricNumbers";
import { offeredMetricsOf, type SectionsDraft } from "./sectionsDraft";
import { newThenAndNowDraft, type ThenAndNowDraft } from "./thenAndNowDraft";
import { thenAndNowSections } from "./thenAndNowSections";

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

describe("offeredNumbersOf", () => {
	const untouched: SectionsDraft = { shownMetricKeys: null, sections: null };
	const offering = (
		key: ReportMetricKey,
		...numbers: string[]
	): IReportTemplates => ({
		...templates,
		templates: [
			{
				templateKey: "then-and-now",
				metrics: [{ key, numbers, startingNumbers: ["p50"] }],
			},
		],
	});

	it("leaves out a number this version has no word for", () => {
		expect(
			offeredNumbersOf(
				untouched,
				offering("cycle-time", "p99", "p85", "p50"),
				"cycle-time",
			),
		).toEqual([
			{ number: "p85", label: "85th", ticked: false },
			{ number: "p50", label: "50th", ticked: true },
		]);
	});

	it.each<[string, IReportTemplates, ReportMetricKey]>([
		[
			"a metric this version has no panel for",
			offering(A_LATER_METRIC, "p50"),
			A_LATER_METRIC,
		],
		[
			"a metric the server does not offer",
			offering("cycle-time", "p50"),
			"wip",
		],
	])("offers no number for %s", (_, offered, key) => {
		expect(offeredNumbersOf(untouched, offered, key)).toEqual([]);
	});
});

describe("everyShownMetricHasANumber", () => {
	it("asks for none of a metric that offers no number this version has a word for", () => {
		const onlyLaterNumbers: IReportTemplates = {
			...templates,
			templates: [
				{
					templateKey: "then-and-now",
					metrics: [{ key: "wip", numbers: ["p99"], startingNumbers: ["p99"] }],
				},
			],
		};

		expect(
			everyShownMetricHasANumber(
				{ shownMetricKeys: null, sections: null },
				onlyLaterNumbers,
			),
		).toBe(true);
	});
});

describe("a move that is not possible", () => {
	const draft: ThenAndNowDraft = {
		...newThenAndNowDraft(),
		shownMetricKeys: ["cycle-time", "wip"],
		readSections: ["throughput", "cycle-time", "wip", "arrivals"].map((id) => ({
			id,
			metricSettings: null,
		})),
	};
	const context = { templates, getTerm: (key: string) => key };

	it.each<[string, ReportMetricKey, "up" | "down"]>([
		["the first shown section up", "cycle-time", "up"],
		["the last shown section down", "wip", "down"],
		["a hidden section down", "arrivals", "down"],
	])("leaves the draft untouched: %s", (_, key, direction) => {
		expect(thenAndNowSections.move(draft, context, key, direction)).toBe(draft);
	});
});
