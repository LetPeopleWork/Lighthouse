import { describe, expect, it } from "vitest";
import {
	type MetricsReportDraft,
	newMetricsReportDraft,
	newReportOf,
	withChart,
	withoutSection,
	withSectionMoved,
} from "./metricsReportDraft";

const withCharts = (...charts: string[]) =>
	charts.reduce(
		(draft, chart) => withChart(draft, chart),
		newMetricsReportDraft(),
	);

const theChartsSent = (draft: MetricsReportDraft) =>
	newReportOf(draft).metrics.sections.map(({ chart }) => chart);

describe("the charts picked for a metrics report", () => {
	it("are sent in the order they were picked, one picked twice also twice", () => {
		expect(
			theChartsSent(withCharts("throughput", "arrivals", "throughput")),
		).toEqual(["throughput", "arrivals", "throughput"]);
	});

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
