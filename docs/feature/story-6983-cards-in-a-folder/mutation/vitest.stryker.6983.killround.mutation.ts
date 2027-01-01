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
			"src/components/Common/Connection/AllowedFolderFields.choice.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.test.tsx",
			"src/components/Common/Connection/allowedFolderPath.separators.test.ts",
			"src/pages/Settings/Connections/AllowedFolders.changes.test.tsx",
			"src/components/Common/Connection/AllowedFolderFields.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.folder.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.anotherTracker.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.couldNotLoad.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.draftVersion.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.itemTypesStep.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.saveOnItsWay.test.tsx",
			"src/components/Common/Connection/allowedFolderPath.test.ts",
			"src/components/Common/ConnectionMapping/connectionMappingWords.test.ts",
			"src/components/Common/ItemListManager/ItemListManager.test.tsx",
			"src/components/Common/ItemListManager/ItemListManager.pastedEntry.test.tsx",
			"src/hooks/useAllowedCardFolders.test.tsx",
			"src/models/WorkTracking/WorkTrackingSystemConnection.authenticationMethodKeys.test.ts",
			"src/models/WorkTracking/nameOfTracker.test.ts",
			"src/modules/connections/folders/allowedCardFoldersOperations.test.ts",
			"src/pages/Connections/Edit/kanbanAsCodeConnection.test.tsx",
			"src/pages/Settings/Connections/AllowedFolders.test.tsx",
			"src/pages/Settings/Connections/ConnectionsSettings.inUse.test.tsx",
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
		// The first run instruments every file and starts cold, so the usual 5 seconds fail on a busy machine.
		testTimeout: 30_000,
		pool: "threads",
		isolate: true,
	},
});
