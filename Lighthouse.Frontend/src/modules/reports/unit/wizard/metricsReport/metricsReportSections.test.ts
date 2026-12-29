import { expect, it } from "vitest";
import { newMetricsReportDraft } from "./metricsReportDraft";
import { metricsReportSections } from "./metricsReportSections";

it("A chart only a later version can draw is not offered for a metrics report", () => {
	const offered = metricsReportSections.offered(newMetricsReportDraft(), {
		getTerm: (key) => key,
		templates: {
			today: "2026-10-02",
			earliestStart: null,
			minimumLengthDays: 14,
			templates: [
				{
					templateKey: "metrics",
					metrics: [],
					charts: [
						{ key: "a-chart-of-a-later-version" },
						{ key: "load-balance-matrix" },
					],
				},
			],
		},
	});

	expect(offered.map(({ name }) => name)).toEqual(["Load Balance Matrix"]);
});
