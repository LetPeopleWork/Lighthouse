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
			"src/components/Common/BaseSettings/GeneralSettingsComponent.test.tsx",
			"src/components/Common/CreateWizards/CreateWizard.boardPicker.test.tsx",
			"src/components/Common/WorkItemTypes/WorkItemTypesComponent.mapping.test.tsx",
			"src/components/DataRetrievalWizards/BoardWizard.couldNotLoad.test.tsx",
			"src/components/DataRetrievalWizards/BoardWizard.test.tsx",
			"src/modules/connections/boards/boardsQuery.test.ts",
			"src/modules/connections/boardsAndChoices.test.ts",
			"src/modules/connections/connectionList.test.ts",
			"src/modules/connections/connectionListMemory.test.tsx",
			"src/modules/connections/fieldsAndMappings.test.ts",
			"src/modules/connections/reads/connectionFromAnswer.test.ts",
			"src/pages/Connections/Edit/connectionEntryPoints.test.tsx",
			"src/pages/Overview/OverviewDashboard.test.tsx",
			"src/pages/Portfolios/Detail/PortfolioDetail.test.tsx",
			"src/pages/Portfolios/Edit/EditUpperUnit.connectionsByPlace.test.tsx",
			"src/pages/Portfolios/Edit/EditUpperUnit.test.tsx",
			"src/pages/Settings/Connections/ConnectionsSettings.inUse.test.tsx",
			"src/pages/Teams/Detail/TeamDetail.test.tsx",
			"src/pages/Teams/Edit/EditTeam.test.tsx",
			"src/pages/Units/Edit/UnitCreate.upperLevel.test.tsx",
			"src/pages/Units/Edit/UnitSaveAddresses.test.tsx",
			"src/pages/Units/unitSettingsConnections.test.tsx",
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
