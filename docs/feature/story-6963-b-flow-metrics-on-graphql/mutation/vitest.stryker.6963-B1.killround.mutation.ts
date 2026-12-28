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
			"src/modules/flow-metrics/TimeAndBlockedOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/charts/blocked/useBlockedCharts.test.ts",
			"src/modules/flow-metrics/charts/flowEfficiency/useFlowEfficiencyTile.test.ts",
			"src/modules/flow-metrics/charts/useChartUnit.test.ts",
			"src/modules/flow-metrics/charts/timePerState/useTimePerState.test.ts",
			"src/modules/flow-metrics/charts/timePerState/useTimePerStateChart.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabTimeAndBlocked.test.tsx",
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
