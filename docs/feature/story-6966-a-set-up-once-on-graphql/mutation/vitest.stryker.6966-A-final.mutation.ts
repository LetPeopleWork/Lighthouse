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
			"src/components/Common/BaseSettings/FlowMetricsConfigurationComponent.settingsResync.test.tsx",
			"src/components/Common/BaseSettings/FlowMetricsConfigurationComponent.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.namedMeasure.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.outlierChip.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.outlierList.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.outlierSwitch.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.outlierViews.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.outliers.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.test.tsx",
			"src/components/Common/Charts/CycleTimeScatterPlotChart.verdictQuestion.test.tsx",
			"src/components/Common/Charts/TimeBlackoutOverlay.test.tsx",
			"src/components/Common/ProjectSettings/ModifyUpperUnitSettings.levelSections.test.tsx",
			"src/components/Common/ProjectSettings/ModifyUpperUnitSettings.test.tsx",
			"src/components/Common/StateMappings/CycleTimesEditor.test.tsx",
			"src/modules/flow-metrics/CycleTimesOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/LeafUnitMetricsOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/ProcessBehaviourOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/SizeAndEstimatesOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/TimeAndBlockedOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/charts/cycleTimes/useCycleTimeCharts.test.ts",
			"src/modules/flow-metrics/dashboard/PrintedChart.test.tsx",
			"src/modules/flow-metrics/reads/blackoutDaysRead.test.ts",
			"src/modules/organisation/blackoutCalendar.test.ts",
			"src/modules/organisation/calendar/blackoutCalendarOperations.test.ts",
			"src/modules/reports/unit/print/MetricsReportAsPdf.test.tsx",
			"src/pages/Common/MetricsView/BaseMetricsView.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabLeafUnitMetrics.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabSizeAndEstimates.test.tsx",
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
