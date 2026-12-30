import { describe, expect, it } from "vitest";
import {
	creationOptionsOf,
	listItemAcrossOf,
	openedReportOf,
} from "./reportAnswers";

describe("a report in the list across units", () => {
	it("is refused when its unit has no name, rather than shown without one", () => {
		const unnamed = {
			id: 4,
			name: "Engagement start",
			templateKey: "then-and-now",
			createdOn: "2026-10-02",
			thenRebuildable: true,
			level: 1,
			number: 7,
			unitName: null,
		};

		expect(() => listItemAcrossOf(unnamed)).toThrow(
			"Received an unexpected response from the server.",
		);
	});
});

describe("a metrics report that was read", () => {
	it("says its type, which its page and the usage data go by", () => {
		const metrics = {
			daysBack: 90,
			from: "2026-07-05",
			to: "2026-10-02",
			sections: [
				{
					id: "s1",
					chart: "throughput",
					title: null,
					settings: null,
					showChart: true,
					list: null,
				},
			],
		};

		expect(
			openedReportOf(
				{
					id: 5,
					name: "Flow review",
					templateKey: "metrics",
					createdOn: "2026-10-02",
					concurrencyToken: "token-1",
					notesInPdf: "NONE",
					shownMetricKeys: [],
					sections: [],
					thenAndNow: null,
					metrics,
				},
				{ level: 1, id: 7 },
			),
		).toMatchObject({ templateKey: "metrics", metrics });
	});
});

describe("what a new report may be made of", () => {
	it("is refused when it offers a type this version has no steps for", () => {
		const ofALaterVersion = {
			today: "2026-10-02",
			minimumLengthDays: 14,
			templates: [
				{
					templateKey: "signal",
					metricKeys: { leaf: [], upper: [] },
					metrics: [],
					charts: { leaf: [], upper: [] },
				},
			],
			units: [],
		};

		expect(() => creationOptionsOf(ofALaterVersion)).toThrow(
			"Received an unexpected response from the server.",
		);
	});
});
