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
			"src/modules/flow-metrics/CycleTimesOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/LeafUnitMetricsOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/ProcessBehaviourOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/SizeAndEstimatesOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/TimeAndBlockedOutsideTheTab.test.tsx",
			"src/modules/flow-metrics/charts/cycleTimes/useCycleTimeCharts.test.ts",
			"src/modules/flow-metrics/dashboard/KeptReads.test.tsx",
			"src/modules/flow-metrics/dashboard/PrintedChart.test.tsx",
			"src/modules/flow-metrics/reads/blackoutPeriodsRead.test.ts",
			"src/modules/organisation/blackoutCalendar.test.ts",
			"src/modules/organisation/calendar/blackoutCalendarOperations.test.ts",
			"src/modules/organisation/refusedChange.test.ts",
			"src/pages/Common/MetricsView/BaseMetricsView.loading.test.tsx",
			"src/pages/Common/MetricsView/BaseMetricsView.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabCycleTimes.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabLeafUnitMetrics.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabProcessBehaviour.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabSizeAndEstimates.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabThroughput.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabTimeAndBlocked.test.tsx",
			"src/pages/Common/MetricsView/MetricsTabWorkInProgress.test.tsx",
			"src/pages/Common/MetricsView/WithinSleOverTimeWidget.test.tsx",
			"src/pages/Common/MetricsView/WithinSleWidget.loading.test.tsx",
			"src/pages/Common/MetricsView/WithinSleWidget.verdicts.test.tsx",
			"src/pages/Portfolios/Detail/PortfolioMetricsView.levelWords.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingTab.test.tsx",
			"src/pages/Settings/Organization/RefreshAndOrderingTab.usageData.test.tsx",
			"src/pages/Settings/Organization/RefreshAndOrderingTab.usageDataHandIn.test.tsx",
			"src/pages/Settings/Organization/organizationTabs.test.tsx",
			"src/pages/Settings/System/BlackoutSettings.test.tsx",
			"src/pages/Teams/Detail/TeamMetricsView.hiddenFeatures.test.tsx",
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
