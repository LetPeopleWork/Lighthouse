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
			"src/modules/reports/ReportsApi.test.ts",
			"src/modules/reports/ReportsApiChanges.test.ts",
			"src/modules/reports/unit/MetricsReportActions.test.tsx",
			"src/modules/reports/unit/ReportList.test.tsx",
			"src/modules/reports/unit/ReportView.editWizard.test.tsx",
			"src/modules/reports/unit/ReportsTab.test.tsx",
			"src/modules/reports/unit/ReportsTab.createWizard.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChangingAMetricsReport.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/CreatingAMetricsReport.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportChangeLaws.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportDraft.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportSections.test.ts",
			"src/modules/reports/unit/wizard/notesInPdf.test.ts",
			"src/modules/reports/unit/wizard/reportRefusalCopy.test.ts",
			"src/modules/reports/unit/wizard/reportTypes.test.ts",
			"src/modules/reports/unit/wizard/reportWizardRules.test.ts",
			"src/modules/reports/unit/wizard/sections/sectionsStepOf.test.ts",
			"src/modules/reports/unit/wizard/thenAndNow/thenAndNowDraft.test.ts",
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
