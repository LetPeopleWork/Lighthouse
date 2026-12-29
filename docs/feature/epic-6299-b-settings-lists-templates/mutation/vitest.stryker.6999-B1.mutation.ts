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
			"src/components/Common/Charts/chartSettings.test.ts",
			"src/components/Common/Charts/PercentileLegend.test.tsx",
			"src/components/Common/Charts/LegendChip.test.tsx",
			"src/components/Common/Charts/legendWithoutToggle.test.tsx",
			"src/components/Common/Charts/CumulativeStateTimeChart.test.tsx",
			"src/components/Common/Charts/FeatureSizeScatterPlotChart.test.tsx",
			"src/components/Common/Charts/FeatureSizeScatterPlotChart.terminology.test.tsx",
			"src/components/Common/Charts/WorkItemAgingChart.test.tsx",
			"src/modules/flow-metrics/charts/cycleTimes/lostCycleTimeNotice.test.ts",
			"src/modules/flow-metrics/charts/cycleTimes/useCycleTimeCharts.test.ts",
			"src/modules/flow-metrics/charts/sizeAndEstimates.test.ts",
			"src/modules/flow-metrics/charts/useChartUnit.test.ts",
			"src/modules/flow-metrics/dashboard/ChartInAFrame.test.tsx",
			"src/modules/flow-metrics/dashboard/PrintedChart.test.tsx",
			"src/modules/reports/reportRefusalFailure.test.ts",
			"src/modules/reports/unit/wizard/reportRefusalCopy.test.ts",
			"src/modules/reports/unit/metricsReport/MetricsReport.settings.test.tsx",
			"src/modules/reports/unit/metricsReport/MetricsReport.test.tsx",
			"src/modules/reports/unit/metricsReport/reportChartSettings.test.ts",
			"src/modules/reports/unit/metricsReport/sectionName.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/ChartSettingsPanel.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportDraft.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportSections.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/metricsReportChangeLaws.test.ts",
			"src/modules/reports/unit/wizard/metricsReport/CreatingAMetricsReport.test.tsx",
			"src/modules/reports/unit/wizard/metricsReport/ChangingAMetricsReport.test.tsx",
			"src/modules/reports/unit/print/PrintedMetricsReport.test.tsx",
			"src/modules/reports/unit/print/MetricsReportAsPdf.test.tsx",
			"src/modules/reports/unit/MetricsReportActions.test.tsx",
			"src/modules/reports/unit/MetricsReportOnTheReportPage.test.tsx",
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
