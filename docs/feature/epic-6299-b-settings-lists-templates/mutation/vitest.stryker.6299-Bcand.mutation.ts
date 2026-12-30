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
			"src/modules/flow-metrics/charts/processBehaviour/useProcessBehaviourChart.test.ts",
			"src/modules/flow-metrics/charts/throughput/ThroughputBody.test.tsx",
			"src/modules/flow-metrics/charts/throughput/useThroughputChart.test.ts",
			"src/modules/flow-metrics/dashboard/ChartInAFrame.test.tsx",
			"src/modules/flow-metrics/dashboard/PrintedChart.test.tsx",
			"src/modules/flow-metrics/dashboard/WhatStandsBelow.test.tsx",
			"src/modules/reports/unit/metricsReport/ItemListTable.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReport.lists.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReport.otherSettings.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReport.settings.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReport.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReportHeader.test.tsx",
			"src/modules/reports/unit/metricsReport/chartNamed.test.ts",
			"src/modules/reports/unit/metricsReport/itemList.order.test.ts",
			"src/modules/reports/unit/metricsReport/itemList.test.ts",
			"src/modules/reports/unit/metricsReport/metricsReportLines.test.ts",
			"src/modules/reports/unit/metricsReport/reportChartSettings.others.test.ts",
			"src/modules/reports/unit/metricsReport/reportChartSettings.percentiles.test.ts",
			"src/modules/reports/unit/metricsReport/reportChartSettings.test.ts",
			"src/modules/reports/unit/metricsReport/reportCharts.test.ts",
			"src/modules/reports/unit/metricsReport/sectionName.test.ts",
			"src/modules/reports/unit/metricsReport/sectionName.words.test.ts",
			"src/modules/reports/unit/metricsReport/useShownSections.test.tsx",
			"src/modules/reports/unit/print/PrintedCharts.usageData.test.tsx",
			"src/modules/reports/unit/print/PrintedMetricsReport.lists.test.tsx",
			"src/modules/reports/unit/print/PrintedMetricsReport.lost.test.tsx",
			"src/modules/reports/unit/print/PrintedMetricsReport.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChangingAMetricsReport.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.choices.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.noUnit.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.unit.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/CreatingAMetricsReport.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/listChoices.noUnit.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/listChoices.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportChangeLaws.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportDraft.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportSections.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportStarts.offered.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportStarts.test.ts",
			"src/pages/Common/MetricsView/WithinSleOverTimeWidget.filledIn.test.tsx",
			"src/pages/Common/MetricsView/WithinSleOverTimeWidget.test.tsx",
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
