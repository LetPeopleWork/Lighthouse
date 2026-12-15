// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.r2.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/components/App/Header/Header.teamsOnlyNav.test.tsx",
			"src/components/Common/OnboardingStepper/levelsSentence.test.ts",
			"src/components/Common/OnboardingStepper/OnboardingStepper.levels.test.tsx",
			"src/models/UsageData/UsageData.test.ts",
			"src/pages/Overview/OverviewDashboard.addUnit.test.tsx",
			"src/pages/Overview/OverviewDashboard.levels.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.addLevel.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.addOnTop.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.ready.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.removeLevel.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.renaming.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.test.tsx",
			"src/pages/Settings/Organization/RenameLevelDialog.fields.test.tsx",
			"src/pages/Settings/Organization/RenameLevelDialog.test.tsx",
			"src/pages/Settings/Organization/useLevelAboveChanges.test.tsx",
			"src/services/Api/levelNumbers.test.ts",
			"src/services/Api/LevelService.test.ts",
		],
		exclude: [
			"**/node_modules/**",
			"**/dist/**",
			"**/.stryker-tmp*/**",
			"**/StrykerOutput/**",
		],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
