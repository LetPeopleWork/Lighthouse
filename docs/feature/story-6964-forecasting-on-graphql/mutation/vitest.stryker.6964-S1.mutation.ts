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
			"src/modules/forecasting/emptiedInput.test.ts",
			"src/modules/forecasting/localeDateFormat.test.ts",
			"src/modules/forecasting/whatIsAsked.test.ts",
			"src/modules/forecasting/reads/forecastReads.test.ts",
			"src/modules/forecasting/manual/ManualForecaster.beyondTheHorizon.test.tsx",
			"src/modules/forecasting/manual/ManualForecaster.test.tsx",
			"src/modules/forecasting/manual/quickPickDays.test.ts",
			"src/modules/forecasting/manual/useManualForecast.test.ts",
			"src/modules/forecasting/new-items/NewItemForecaster.test.tsx",
			"src/modules/forecasting/new-items/useNewItemForecast.test.ts",
			"src/utils/date/localDate.test.ts",
			"src/modules/flow-metrics/reads/flowItemFields.test.ts",
			"src/pages/Teams/Detail/TeamForecastView.test.tsx",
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
