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
			"src/components/App/Header/Header.test.tsx",
			"src/components/App/Header/UpdateAllButton.test.tsx",
			"src/components/Common/OnboardingStepper/OnboardingStepper.levels.test.tsx",
			"src/components/Common/OnboardingStepper/OnboardingStepper.licenseCheck.test.tsx",
			"src/components/Common/OnboardingStepper/OnboardingStepper.test.tsx",
			"src/models/Levels/wordsOfLevel.test.ts",
			"src/modules/reports/all/OwnerStep.test.tsx",
			"src/modules/reports/all/ReportsPage.combinedPdf.test.tsx",
			"src/modules/reports/all/ReportsPage.listedOnce.test.tsx",
			"src/modules/reports/all/ReportsPage.pickLimit.test.tsx",
			"src/modules/reports/all/ReportsPage.reading.test.tsx",
			"src/modules/reports/all/ReportsPage.removal.test.tsx",
			"src/modules/reports/all/ReportsPage.test.tsx",
			"src/modules/reports/all/ReportsPage.usageData.consent.test.tsx",
			"src/modules/reports/all/ReportsPage.usageData.test.tsx",
			"src/modules/reports/all/pickLimit.test.ts",
			"src/modules/reports/all/useSelectionActions.test.tsx",
			"src/pages/Connections/Edit/connectionEntryPoints.test.tsx",
			"src/pages/Overview/OverviewDashboard.addUnit.test.tsx",
			"src/pages/Overview/OverviewDashboard.everyLevel.test.tsx",
			"src/pages/Overview/OverviewDashboard.levels.test.tsx",
			"src/pages/Overview/OverviewDashboard.licenseCheck.test.tsx",
			"src/pages/Overview/OverviewDashboard.test.tsx",
			"src/pages/Overview/TextsAboutEveryLevel.test.tsx",
			"src/pages/Settings/DatabaseManagement/DatabaseManagementSettings.test.tsx",
			"src/pages/Settings/DatabaseManagement/DatabaseManagementSettingsBetweenRestores.test.tsx",
			"src/pages/Settings/DemoData/DemoDataSettings.test.tsx",
			"src/pages/Settings/Rbac/RbacSettings.test.tsx",
			"src/pages/Settings/Rbac/RbacSettingsAdminOnAll.test.tsx",
			"src/pages/Settings/Rbac/RbacSettingsEveryoneSignedIn.test.tsx",
			"src/pages/Settings/Rbac/RbacSettingsViewerOnAll.test.tsx",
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
