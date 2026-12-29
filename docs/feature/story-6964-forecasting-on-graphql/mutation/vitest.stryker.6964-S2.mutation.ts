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
			"src/components/Common/Charts/ThroughputChart/forecastFilterConditions.test.ts",
			"src/modules/forecasting/reality-check/RealityCheckPeriodGroup.test.tsx",
			"src/modules/forecasting/backtest/useBacktest.startValues.test.ts",
			"src/modules/forecasting/backtest/BacktestThroughputChart.test.tsx",
			"src/modules/forecasting/backtest/BacktestForecaster.wiring.test.tsx",
			"src/modules/forecasting/backtest/BacktestForecaster.test.tsx",
			"src/modules/forecasting/backtest/BacktestResultDisplay.test.tsx",
			"src/modules/forecasting/backtest/backtestFormRules.test.ts",
			"src/modules/forecasting/backtest/backtestRefusalSentence.test.ts",
			"src/modules/forecasting/backtest/useBacktest.test.ts",
			"src/modules/forecasting/emptiedInput.test.ts",
			"src/modules/forecasting/localeDateFormat.test.ts",
			"src/modules/forecasting/manual/ManualForecaster.beyondTheHorizon.test.tsx",
			"src/modules/forecasting/manual/ManualForecaster.test.tsx",
			"src/modules/forecasting/manual/quickPickDays.test.ts",
			"src/modules/forecasting/manual/useManualForecast.test.ts",
			"src/modules/forecasting/new-items/NewItemForecaster.test.tsx",
			"src/modules/forecasting/new-items/useNewItemForecast.test.ts",
			"src/modules/forecasting/reads/filterChoice.test.ts",
			"src/modules/forecasting/reads/forecastReads.test.ts",
			"src/modules/forecasting/reality-check/RealityCheckWiring.test.tsx",
			"src/modules/forecasting/reality-check/realityCheckCopy.test.ts",
			"src/modules/forecasting/reality-check/realityCheckGrading.test.ts",
			"src/modules/forecasting/reality-check/useRealityCheck.latestReporter.test.ts",
			"src/modules/forecasting/reality-check/useRealityCheck.newerQuestion.test.ts",
			"src/modules/forecasting/reality-check/useRealityCheck.test.ts",
			"src/modules/forecasting/whatIsAsked.test.ts",
			"src/pages/Teams/Detail/TeamForecastView.test.tsx",
			"src/pages/Teams/Detail/TeamForecastView.unitSettings.test.tsx",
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
		// The first run instruments every file and starts cold, so the usual 5 seconds fail on a busy machine.
		testTimeout: 30_000,
		pool: "threads",
		isolate: true,
	},
});
