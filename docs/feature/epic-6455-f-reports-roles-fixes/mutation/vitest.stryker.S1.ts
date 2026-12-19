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
			"src/pages/Common/Reports/**/*.test.ts",
			"src/pages/Common/Reports/**/*.test.tsx",
			"src/pages/Reports/**/*.test.ts",
			"src/pages/Reports/**/*.test.tsx",
			"src/models/Reports/*.test.ts",
			"src/services/Api/ReportService.test.ts",
			"src/hooks/useLevelWords.test.tsx",
			"src/components/Common/DataOverviewTable/DataOverviewTable*.test.tsx",
			"src/pages/Overview/OverviewDashboard*.test.tsx",
			"src/pages/Portfolios/Detail/PortfolioDetail.reportsTab.test.tsx",
			"src/pages/Teams/Detail/TeamDetail.reportsTab.test.tsx",
			"src/pages/Units/Detail/UnitAddress.test.tsx",
			"src/pages/Units/Detail/UnitDetail.anyLevel.test.tsx",
		],
		exclude: ["**/*.westOfUtc.test.*", "**/node_modules/**", "**/dist/**", "**/.stryker-tmp*/**", "**/StrykerOutput/**"],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
