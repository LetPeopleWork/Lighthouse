// @ts-nocheck
import { defineConfig } from "vitest/config";
import { EXPECTED_TEST_FAILURE } from "./src/tests/ExpectedTestFailure.ts";

export default defineConfig({
	test: {
		globals: true,
		// A failure a test provokes on purpose is not a broken run; Stryker crashes on one it cannot print.
		onUnhandledError: (error) => error.name !== EXPECTED_TEST_FAILURE,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: {
			VITE_API_SERVICE_TYPE: "DEMO",
		},
		css: {
			modules: {
				classNameStrategy: "non-scoped",
			},
		},
		// Only the specs that cover the mutated files run; sweeping the whole suite per mutant runs out of node heap.
		include: [
			"src/components/Common/Charts/BarRunChart.test.tsx",
			"src/components/Common/Charts/BlockedItemsOverTimeChart.test.tsx",
			"src/components/Common/Charts/PredictabilityScore.test.tsx",
			"src/modules/flow-metrics/charts/cycleTimes/useCycleTimeCharts.test.ts",
			"src/modules/flow-metrics/charts/useChartUnit.test.ts",
			"src/modules/flow-metrics/dashboard/PrintedChart.test.tsx",
			"src/modules/reports/unit/ReportView.test.tsx",
			"src/modules/reports/unit/print/PrintFrameHost.test.tsx",
			"src/modules/reports/unit/print/PrintedMetricsReport.test.tsx",
			"src/modules/reports/unit/print/PrintedPages.test.tsx",
			"src/modules/reports/unit/print/ReportPrintPage.lighthouseMark.test.tsx",
			"src/modules/reports/unit/print/ReportPrintPage.loading.test.tsx",
			"src/modules/reports/unit/print/bundleLook.test.ts",
			"src/modules/reports/unit/print/usePrintedSections.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/CreatingAMetricsReport.test.tsx",
		],
		exclude: [
			"**/node_modules/**",
			"**/dist/**",
			"**/.stryker-tmp*/**",
			"**/StrykerOutput/**",
		],
		server: {
			deps: {
				inline: [/@mui\//, /react-transition-group/],
			},
		},
		pool: "threads",
		isolate: true,
	},
});
