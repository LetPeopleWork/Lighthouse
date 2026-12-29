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
			"src/modules/flow-metrics/chartReads.enforcement.test.ts",
			"src/modules/flow-metrics/charts/useChartUnit.test.ts",
			"src/modules/reports/all/BulkReportWizard.ownersStatus.test.tsx",
			"src/modules/reports/unit/ReportSectionOrder.test.tsx",
			"src/modules/reports/unit/ReportSections.test.tsx",
			"src/modules/reports/unit/ReportView.editWizard.test.tsx",
			"src/modules/reports/unit/ReportsTab.createWizard.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReport.settings.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReport.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReportHeader.test.tsx",
			"src/modules/reports/unit/metricsReport/chartNamed.test.ts",
			"src/modules/reports/unit/metricsReport/metricsReportLines.test.ts",
			"src/modules/reports/unit/metricsReport/reportChartSettings.test.ts",
			"src/modules/reports/unit/metricsReport/reportCharts.test.ts",
			"src/modules/reports/unit/metricsReport/sectionName.test.ts",
			"src/modules/reports/unit/metricsReport/sectionName.words.test.ts",
			"src/modules/reports/unit/metricsReport/useShownSections.test.tsx",
			"src/modules/reports/unit/wizard/ReportWizard.sectionPicker.test.tsx",
			"src/modules/reports/unit/wizard/TypeStep.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.choices.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/CreatingAMetricsReport.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportChangeLaws.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportSections.test.ts",
			"src/modules/reports/unit/wizard/sections/SectionPicker.test.tsx",
			"src/modules/reports/unit/wizard/sections/SectionsStepOfAnyType.test.tsx",
			"src/modules/reports/unit/wizard/sections/newSectionId.test.ts",
			"src/modules/reports/unit/wizard/sections/sectionPickingLaws.test.ts",
			"src/modules/reports/unit/wizard/sections/sectionsStepOf.test.ts",
			"src/modules/reports/unit/wizard/thenAndNow/ThenAndNowSectionsWithoutCheckboxes.test.tsx",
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
