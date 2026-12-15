// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.6844.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/pages/Units/Detail/ItemsWithoutParentNote.test.tsx",
			"src/pages/Portfolios/Detail/UpperUnitFeatureList.test.tsx",
			"src/pages/Portfolios/Detail/UpperUnitFeatureList.datesAndProgress.test.tsx",
			"src/pages/Portfolios/Detail/UpperUnitFeatureList.withoutParent.test.tsx",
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
