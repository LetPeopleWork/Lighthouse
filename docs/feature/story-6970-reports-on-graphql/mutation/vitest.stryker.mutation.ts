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
			"src/services/Api/askGraphQl.unusualAnswers.test.ts",
			"src/modules/reports/ReportsApi.test.ts",
			"src/modules/reports/ReportsApiReport.test.ts",
			"src/modules/reports/ReportsApiChanges.test.ts",
			"src/modules/reports/unit/ReportsTab.createWizard.test.tsx",
			"src/modules/reports/unit/thenRebuildCopy.test.ts",
			"src/modules/reports/unit/wizard/reportWizardRules.test.ts",
			"src/modules/reports/unit/wizard/thenAndNow/thenAndNowDraft.test.ts",
			"src/modules/reports/unit/ReportView.test.tsx",
			"src/modules/reports/reportRefusalFailure.test.ts",
			"src/modules/reports/unit/ReportView.editWizard.test.tsx",
			"src/modules/reports/unit/ReportsTab.access.test.tsx",
			"src/modules/reports/unit/ReportsTab.test.tsx",
			"src/modules/reports/unit/print/printFailureLook.test.ts",
			"src/modules/reports/unit/reportReadFailures.test.ts",
			"src/modules/reports/unit/wizard/reportRefusalCopy.test.ts",
			"src/modules/reports/ReportsApiNotes.test.ts",
			"src/modules/reports/unit/reportNoteRefusalCopy.test.ts",
			"src/modules/reports/unit/ReportNotes.add.test.tsx",
			"src/modules/reports/unit/ReportNotes.byline.test.ts",
			"src/modules/reports/unit/ReportNotes.change.test.tsx",
			"src/modules/reports/unit/ReportNotes.reader.test.tsx",
			"src/modules/reports/unit/summaryLines.test.ts",
			"src/modules/reports/unit/useReportNotes.test.ts",
			"src/modules/reports/unit/panels/ThroughputPanel.test.tsx",
			"src/modules/reports/unit/panels/DailySpreadPanel.test.tsx",
			"src/modules/reports/unit/panels/thenNowComparison.test.ts",
			"src/modules/reports/unit/panels/changeSummary.test.ts",
			"src/modules/reports/ReportsApiAcrossUnits.test.ts",
			"src/modules/reports/reportAnswers.test.ts",
			"src/modules/reports/all/bulkWizardSteps.test.ts",
			"src/modules/reports/all/BulkResult.test.ts",
			"src/modules/reports/all/useBulkReportCreation.test.ts",
			"src/modules/reports/all/useBulkReportRemoval.test.tsx",
			"src/modules/reports/all/BulkReportWizard.test.tsx",
			"src/modules/reports/all/BulkReportWizard.upperUnits.test.tsx",
			"src/modules/reports/all/BulkReportWizard.openings.test.tsx",
			"src/modules/reports/all/ReportsPage.test.tsx",
			"src/modules/reports/all/ReportsPage.reading.test.tsx",
			"src/modules/reports/all/ReportsPage.usageData.test.tsx",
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
