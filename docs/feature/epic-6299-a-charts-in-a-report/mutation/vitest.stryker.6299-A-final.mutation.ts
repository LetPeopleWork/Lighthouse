// @ts-nocheck
import { defineConfig } from "vitest/config";
import { EXPECTED_TEST_FAILURE } from "./src/tests/ExpectedTestFailure.ts";

export default defineConfig({
	test: {
		globals: true,
		// The report-as-PDF tests run longer than the usual limit once instrumented on a loaded machine.
		testTimeout: 60000,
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
			"src/components/Common/Charts/BaseRunChart.test.tsx",
			"src/components/Common/Charts/LoadBalanceMatrixChart.test.tsx",
			"src/components/Common/Charts/PredictabilityScore.test.tsx",
			"src/components/Common/Charts/TotalWorkItemAgeRunChart.test.tsx",
			"src/modules/flow-metrics/charts/arrivals/useArrivalsChart.test.ts",
			"src/modules/flow-metrics/charts/throughput/ThroughputBody.test.tsx",
			"src/modules/flow-metrics/charts/throughput/useThroughputChart.test.ts",
			"src/modules/flow-metrics/dashboard/ChartInAFrame.test.tsx",
			"src/modules/reports/unit/ReportView.test.tsx",
			"src/modules/reports/unit/ReportsTab.test.tsx",
			"src/modules/reports/unit/metricsReport/chartNamed.test.ts",
			"src/modules/reports/unit/print/PrintedMetricsReport.test.tsx",
			"src/utils/charts/chartWords.test.ts",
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
