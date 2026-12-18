// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.S2.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/components/Common/Authorization/ScopedMembershipManager*.test.tsx",
			"src/components/Common/Authorization/ScopedGroupMappingManager*.test.tsx",
			"src/hooks/useScopedAccess.test.ts",
			"src/hooks/useUnitLists*.test.tsx",
			"src/models/Authorization/*.test.ts",
			"src/pages/Portfolios/Detail/PortfolioDetailAccessTab.test.tsx",
			"src/pages/Teams/Detail/TeamDetailAccessTab.test.tsx",
			"src/pages/Settings/ApiKeys/*.test.tsx",
			"src/pages/Settings/ApiKeys/*.test.ts",
			"src/pages/Settings/Rbac/*.test.tsx",
		],
		exclude: ["**/node_modules/**", "**/dist/**", "**/.stryker-tmp*/**", "**/StrykerOutput/**"],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
