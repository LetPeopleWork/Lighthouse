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
			"src/modules/organisation/levelsAndUpgradeNotes.test.ts",
			"src/modules/organisation/refusedChange.test.ts",
			"src/modules/organisation/wordsSwitchesAndFreshness.test.ts",
			"src/pages/Settings/Organization/LevelsBox.addLevel.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.addOnTop.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.removeLevel.test.tsx",
			"src/pages/Settings/Organization/UpgradeNotesBox.dismissal.test.tsx",
			"src/pages/Settings/Organization/UpgradeNotesBox.test.tsx",
			"src/pages/Settings/Organization/useTopLevelChanges.test.tsx",
			"src/services/Api/levelNumbers.test.ts",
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
