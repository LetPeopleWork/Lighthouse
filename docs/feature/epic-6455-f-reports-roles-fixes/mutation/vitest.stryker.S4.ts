// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.S4.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/pages/Portfolios/Detail/**/*.test.ts",
			"src/pages/Portfolios/Detail/**/*.test.tsx",
			"src/components/Common/FeatureListDataGrid/**/*.test.ts",
			"src/components/Common/FeatureListDataGrid/**/*.test.tsx",
		],
		exclude: ["**/*.westOfUtc.test.*", "**/node_modules/**", "**/dist/**", "**/.stryker-tmp*/**", "**/StrykerOutput/**"],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
