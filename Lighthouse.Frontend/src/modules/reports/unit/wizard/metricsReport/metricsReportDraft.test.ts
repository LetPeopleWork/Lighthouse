import { describe, expect, it } from "vitest";
import type { IMetricsReport } from "../../../models/Report";
import {
	type MetricsReportDraft,
	metricsReportDraftOf,
	newMetricsReportDraft,
	newReportOf,
	reportChangeOf,
	withChart,
	withoutSection,
	withSectionMoved,
} from "./metricsReportDraft";

const withCharts = (...charts: string[]) =>
	charts.reduce(
		(draft, chart) => withChart(draft, chart),
		newMetricsReportDraft(),
	);

/** Three charts, the one in the middle only a later version can draw. */
const theStoredReport: IMetricsReport = {
	templateKey: "metrics",
	id: 5,
	name: "Metrics, last 45 days",
	ownerLevel: 1,
	ownerId: 7,
	createdOn: "2026-09-01",
	concurrencyToken: "token-1",
	notesInPdf: "NONE",
	metrics: {
		daysBack: 45,
		from: "2026-08-19",
		to: "2026-10-02",
		sections: [
			{ id: "s1", chart: "throughput" },
			{ id: "s9", chart: "burn-up" },
			{ id: "s3", chart: "arrivals" },
		],
	},
};

const theChartsSent = (draft: MetricsReportDraft) =>
	newReportOf(draft).metrics.sections.map(({ chart }) => chart);

describe("the charts picked for a metrics report", () => {
	it("are removed and moved one by one, also where the same chart is there twice", () => {
		const draft = withCharts("throughput", "arrivals", "throughput");
		const last = draft.sections[2].id;

		expect(theChartsSent(withoutSection(draft, last))).toEqual([
			"throughput",
			"arrivals",
		]);
		expect(theChartsSent(withSectionMoved(draft, last, "up"))).toEqual([
			"throughput",
			"throughput",
			"arrivals",
		]);
	});

	it("keep their identities apart when one is picked again after another was removed", () => {
		const draft = withCharts("throughput", "arrivals", "aging");
		const again = withChart(
			withoutSection(draft, draft.sections[0].id),
			"arrivals",
		);

		expect(new Set(again.sections.map(({ id }) => id)).size).toBe(3);
	});
});

describe("a metrics report being changed", () => {
	const draft = metricsReportDraftOf(theStoredReport);

	it("names only the days when only they were changed, and keeps its name", () => {
		expect(reportChangeOf({ ...draft, daysBack: "30" })).toEqual({
			name: "Metrics, last 45 days",
			shownMetricKeys: [],
			metrics: { daysBack: 30 },
		});
	});

	it("names only the charts when only they were changed, and leaves one of a later version where it was", () => {
		expect(reportChangeOf(withSectionMoved(draft, "s3", "up")).metrics).toEqual(
			{
				sections: [
					{ id: "s3", chart: "arrivals" },
					{ id: "s9", chart: "burn-up" },
					{ id: "s1", chart: "throughput" },
				],
			},
		);
	});
});

it("a chart shown again is sent as shown, also where nothing says so", () => {
	const [first, ...rest] = theStoredReport.metrics.sections;
	const stored = metricsReportDraftOf({
		...theStoredReport,
		metrics: {
			...theStoredReport.metrics,
			sections: [{ ...first, showChart: false }, ...rest],
		},
	});

	const change = reportChangeOf({ ...stored, sections: [first, ...rest] });

	expect(change.metrics?.sections?.[0]).toEqual({
		id: "s1",
		chart: "throughput",
		showChart: true,
	});
});
