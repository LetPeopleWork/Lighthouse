// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.6841.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/components/Common/DataOverviewTable/DataOverviewTable.reportsAndDeliveries.test.tsx",
			"src/components/Common/DataOverviewTable/DataOverviewTable.test.tsx",
			"src/hooks/usePageFreshQuery.test.tsx",
			"src/hooks/unitListsOwnChanges.test.tsx",
			"src/hooks/useUnitLists.rerender.test.tsx",
			"src/hooks/useUnitLists.everyUpperLevel.test.tsx",
			"src/components/Common/CreateWizards/RefusedCreateShowsServerWords.test.tsx",
			"src/models/Units/unitAddress.test.ts",
			"src/models/Units/unitAddress.edit.test.ts",
			"src/pages/Overview/OverviewDashboard.licenseCheck.test.tsx",
			"src/pages/Overview/OverviewDashboard.levels.test.tsx",
			"src/pages/Overview/OverviewDashboard.test.tsx",
			"src/pages/Overview/OverviewDashboard.addUnit.test.tsx",
			"src/pages/Overview/OverviewDashboard.everyLevel.test.tsx",
			"src/pages/Portfolios/Edit/EditPortfolio.licenseCheck.test.tsx",
			"src/pages/Portfolios/Edit/EditPortfolio.test.tsx",
			"src/pages/Portfolios/UpperUnitAddressWithoutALevel.test.tsx",
			"src/pages/Units/Edit/UnitSaveAddresses.test.tsx",
			"src/pages/Units/Detail/UnitDetail.anyLevel.test.tsx",
			"src/pages/Units/Detail/UnitAddress.test.tsx",
			"src/pages/Units/UnitPages.test.tsx",
			"src/services/Api/UnitService.test.ts",
			"src/services/Api/UnitService.levels.test.ts",
			"src/services/Api/UnitService.lists.test.ts",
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
