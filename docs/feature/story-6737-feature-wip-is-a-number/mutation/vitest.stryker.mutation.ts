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
		// Stryker reruns the suite per mutant; sweeping every spec file OOMs the node heap, so the
		// mutation run sees only the specs covering the mutated lines (Story 6737).
		include: [
			"src/components/Common/BaseSettings/FlowMetricsConfigurationComponent.test.tsx",
			"src/components/Common/BaseSettings/FlowMetricsConfigurationComponent.settingsResync.test.tsx",
			"src/models/Team/TeamSettings.test.ts",
			"src/components/Common/CreateWizards/CreateTeamWizard.test.tsx",
			"src/components/Common/QuickSettings/FeatureWipQuickSetting.test.tsx",
			"src/components/Common/QuickSettings/PortfolioFeatureWipQuickSetting.test.tsx",
			"src/components/Common/QuickSettings/WipSettingDialog.test.tsx",
			"src/components/Common/Team/ModifyTeamSettings.test.tsx",
			"src/pages/Teams/Detail/TeamMetricsView.test.tsx",
			"src/pages/Teams/Detail/TeamMetricsView.agingColumns.test.tsx",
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
