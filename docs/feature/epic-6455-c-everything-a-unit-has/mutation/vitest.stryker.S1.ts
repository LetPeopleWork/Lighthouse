// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.S1.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/components/App/Header/Header*.test.tsx",
			"src/components/Common/DataOverviewTable/*.test.tsx",
			"src/components/Common/Charts/ProcessBehaviourChart*.test.tsx",
			"src/components/Common/FilterBar/*.test.tsx",
			"src/components/Common/ProjectSettings/UnitSizeNote*.test.tsx",
			"src/hooks/useLevelItemWords*.test.tsx",
			"src/models/Levels/*.test.ts",
			"src/pages/Common/MetricsView/*.test.ts",
			"src/pages/Common/MetricsView/*.test.tsx",
			"src/pages/Overview/*.test.tsx",
			"src/pages/Portfolios/Detail/PortfolioMetricsView*.test.tsx",
			"src/services/TerminologyContext*.test.tsx",
		],
		exclude: ["**/node_modules/**", "**/dist/**", "**/.stryker-tmp*/**", "**/StrykerOutput/**"],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
