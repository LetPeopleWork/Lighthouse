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
			"src/components/Common/Connection/connectionFormRules.test.ts",
			"src/components/Common/Connection/connectionSecretFields.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.anotherTracker.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.couldNotLoad.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.draftVersion.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.itemTypesStep.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.saveOnItsWay.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.test.tsx",
			"src/components/Common/Connection/EstimationDefaultEditor.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.addressChange.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.mappingLink.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.signInRights.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.test.tsx",
			"src/components/Common/Connection/SecretHandlingNotice.test.tsx",
			"src/components/Common/Connection/UpdateQuestion.test.tsx",
			"src/components/Common/Connection/useConnectionSave.changedMeanwhile.test.ts",
			"src/components/Common/Connection/useConnectionSave.lateAnswer.test.ts",
			"src/components/Common/Connection/useConnectionSave.test.ts",
			"src/components/Common/Connection/whatASaveAsks.test.ts",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.connectionsByPlace.test.tsx",
			"src/hooks/useTrackersFillingEveryLevel.test.tsx",
			"src/models/WorkTracking/levelReach.test.ts",
			"src/modules/connections/connectionInItsForm.test.ts",
			"src/modules/connections/connectionList.test.ts",
			"src/pages/Connections/Edit/connectionEntryPoints.test.tsx",
			"src/pages/Connections/Edit/EditConnection.couldNotLoad.test.tsx",
			"src/pages/Connections/Edit/EditConnection.fieldChange.test.tsx",
			"src/pages/Connections/Edit/EditConnection.refusedSave.test.tsx",
			"src/pages/Connections/Edit/EditConnection.test.tsx",
			"src/pages/Connections/Edit/EditConnection.usageData.test.tsx",
			"src/pages/Settings/Connections/ConnectionsSettings.test.tsx",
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
