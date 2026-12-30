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
			"src/modules/reports/unit/reportItemWords.test.tsx",
			"src/modules/reports/unit/ReportArrivalsNumbers.test.tsx",
			"src/modules/reports/unit/ReportSections.test.tsx",
			"src/modules/reports/unit/ReportSectionOrder.test.tsx",
			"src/modules/reports/unit/ThenAndNowSummary.test.tsx",
			"src/modules/reports/unit/summaryLines.test.ts",
			"src/modules/reports/unit/metricsReport/itemList.test.ts",
			"src/modules/reports/unit/metricsReport/sectionName.test.ts",
			"src/modules/reports/unit/metricsReport/sectionName.words.test.ts",
			"src/modules/reports/unit/metricsReport/useShownSections.test.tsx",
			"src/modules/reports/unit/panels/ArrivalsPanel.sides.test.tsx",
			"src/modules/reports/unit/panels/ArrivalsPanel.test.tsx",
			"src/modules/reports/unit/panels/ThroughputPanel.test.tsx",
			"src/modules/reports/unit/panels/thenNowComparison.test.ts",
			"src/modules/reports/unit/print/PrintedMetricsReport.lists.test.tsx",
			"src/modules/reports/unit/print/reportPrintRoutes.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.choices.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.noUnit.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.unit.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportSections.test.ts",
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
