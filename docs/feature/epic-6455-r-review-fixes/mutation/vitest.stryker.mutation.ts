// @ts-nocheck
import { defineConfig } from "vitest/config";

export default defineConfig({
	test: {
		globals: true,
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
		// The mutation run sees only the specs covering the mutated files; sweeping the whole suite exhausts the node heap.
		include: [
			"src/pages/Units/Edit/UnitCreate.upperLevel.test.tsx",
			"src/hooks/useLevelWords.test.tsx",
			"src/components/Common/WorkItemTypes/WorkItemTypesComponent.mapping.test.tsx",
			"src/components/Common/StatesList/StatesList.test.tsx",
			"src/components/Common/StatesList/StatesList.stateMappings.test.tsx",
			"src/components/Common/BaseSettings/GeneralSettingsComponent.test.tsx",
			"src/components/Common/ProjectSettings/ModifyUpperUnitSettings.test.tsx",
			"src/pages/Common/Reports/print/reportPrintRoutes.test.tsx",
			"src/pages/Settings/Refresh/RefreshSettingUpdater.test.tsx",
			"src/pages/Settings/Refresh/RefreshSettingUpdater.values.test.tsx",
			"src/pages/Settings/Organization/UpgradeNotesBox.test.tsx",
			"src/pages/Settings/Organization/UpgradeNotesBox.dismissal.test.tsx",
			"src/pages/Portfolios/Detail/PortfolioMetricsView.agingColumns.test.tsx",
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
