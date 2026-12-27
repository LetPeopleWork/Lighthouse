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
			"src/modules/flow-metrics/ThroughputOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/charts/TotalBody.test.tsx",
			"src/modules/flow-metrics/charts/arrivals/useArrivalsChart.test.ts",
			"src/modules/flow-metrics/charts/chartUnit.test.ts",
			"src/modules/flow-metrics/charts/throughput/ThroughputBody.test.tsx",
			"src/modules/flow-metrics/charts/throughput/useThroughputChart.test.ts",
			"src/modules/flow-metrics/charts/useChartUnit.test.ts",
			"src/modules/flow-metrics/dashboard/KeptReads.test.tsx",
			"src/modules/flow-metrics/dashboard/metricsDataModules.test.tsx",
			"src/modules/flow-metrics/dashboard/useMetricsData.test.ts",
			"src/modules/flow-metrics/reads/itemsPerDay.test.ts",
			"src/modules/flow-metrics/reads/metricRead.test.ts",
			"src/modules/flow-metrics/reads/metricTotal.test.ts",
			"src/components/Common/Charts/ThroughputChart/ThroughputChartFilterToggle.test.tsx",
			"src/components/Common/Charts/ThroughputChart/forecastFilterConditions.test.ts",
			"src/models/Metrics/RunChartData.test.ts",
			"src/pages/Common/MetricsView/MetricsTabThroughput.test.tsx",
			"src/pages/Common/MetricsView/BaseMetricsView.test.tsx",
			"src/pages/Common/MetricsView/BaseMetricsView.loading.test.tsx",
			"src/pages/Common/MetricsView/categoryMetadata.test.ts",
			"src/pages/Teams/Detail/TeamMetricsView.test.tsx",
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
