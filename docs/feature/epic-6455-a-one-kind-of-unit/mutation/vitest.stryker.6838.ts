// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.6838.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/pages/Portfolios/Detail/ItemsHeldElsewhereNote.test.tsx",
			"src/pages/Portfolios/Detail/UpperUnitFeatureList*.test.tsx",
			"src/pages/Settings/Organization/UpgradeNotesBox*.test.tsx",
			"src/pages/Settings/Organization/movedItemSentence.test.ts",
			"src/services/Api/FeatureService.test.ts",
			"src/services/Api/LevelService.test.ts",
			"src/services/Api/levelNumbers.test.ts",
		],
		exclude: ["**/node_modules/**", "**/dist/**", "**/.stryker-tmp*/**", "**/StrykerOutput/**"],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
