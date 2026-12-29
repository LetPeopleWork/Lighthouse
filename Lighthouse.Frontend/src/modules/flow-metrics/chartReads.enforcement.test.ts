import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";
import { sourceRoot, sourcesReachedFrom } from "../../tests/sourcesReached";
import { chartWidgets } from "./dashboard/chartWidgets";
import { largeChartsOf } from "./dashboard/largeCharts";

/**
 * A chart asks the server through the reads of the flow metrics alone. They are what a frame shows as loading or failed, and what
 * a PDF waits for: a chart that asked past them would be printed without its answer, or with one from before.
 */
const reached = sourcesReachedFrom(
	"modules/flow-metrics/dashboard/PrintedChart.tsx",
);

const naming = (pattern: RegExp, files: readonly string[]) =>
	files
		.filter((file) =>
			pattern.test(readFileSync(resolve(sourceRoot, file), "utf8")),
		)
		.toSorted((a, b) => a.localeCompare(b));

const under = (...folders: string[]) =>
	reached.filter((file) => folders.some((folder) => file.startsWith(folder)));

describe("What a large chart is drawn with", () => {
	it("is known for every one of them", () => {
		const charts = new Set([
			...largeChartsOf("leaf"),
			...largeChartsOf("upper"),
		]);

		expect(charts.size).toBe(23);
		expect(Object.keys(chartWidgets)).toEqual(
			expect.arrayContaining([...charts]),
		);
		expect(reached).toEqual(
			expect.arrayContaining([
				"components/Common/Charts/WorkDistributionChart.tsx",
				"pages/Common/MetricsView/WithinSleOverTimeWidget.tsx",
			]),
		);
	});

	it("asks no service by itself", () => {
		expect(
			naming(
				/ApiServiceContext|\buseQuery\b|\baskGraphQl\b/,
				under("components/Common/Charts/", "pages/Common/MetricsView/"),
			),
		).toEqual([]);
	});

	it("is given a service only to make a read of it", () => {
		expect(naming(/ApiServiceContext/, under("modules/flow-metrics/"))).toEqual(
			[
				"modules/flow-metrics/charts/cycleTimes/useCycleTimeScatterplot.tsx",
				"modules/flow-metrics/charts/useChartUnit.ts",
				"modules/flow-metrics/charts/workDistribution/useWorkDistributionChart.tsx",
			],
		);
	});

	it("asks its questions where paper is told from the screen", () => {
		const asking = naming(
			/\buseQuer(?:y|ies)\b/,
			under("modules/flow-metrics/"),
		);

		expect(asking).toEqual([
			"modules/flow-metrics/charts/overTime/useChosenRecord.ts",
			"modules/flow-metrics/charts/useChartUnit.ts",
			"modules/flow-metrics/reads/useMetricRead.ts",
		]);
		expect(naming(/\busePrintedSince\(\)/, asking)).toEqual(asking);
	});
});
