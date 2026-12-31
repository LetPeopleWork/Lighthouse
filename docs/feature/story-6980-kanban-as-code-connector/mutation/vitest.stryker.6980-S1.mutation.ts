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
			"src/components/Common/Connection/CreateConnectionWizard.anotherTracker.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.couldNotLoad.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.draftVersion.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.itemTypesStep.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.saveOnItsWay.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.addressChange.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.mappingLink.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.signInRights.test.tsx",
			"src/components/DataRetrievalWizards/CsvUploadWizard.test.tsx",
			"src/models/Common/DataRetrievalSchemaDefaults.serviceNow.test.ts",
			"src/models/WorkTracking/WorkTrackingSystemConnection.serviceNow.test.ts",
			"src/modules/connections/reads/connectionFromAnswer.test.ts",
			"src/pages/Connections/Edit/EditConnection.test.tsx",
			"src/pages/Connections/Edit/EditConnection.usageData.test.tsx",
			"src/pages/Settings/Connections/AdditionalFieldsEditor.predefined.test.tsx",
			"src/components/Common/BaseSettings/GeneralSettingsComponent.test.tsx",
			"src/components/Common/Connection/ModifyConnectionSettings.test.tsx",
			"src/components/Common/Connection/connectionFormRules.test.ts",
			"src/components/Common/Connection/connectionSecretFields.test.tsx",
			"src/components/Common/ConnectionMapping/connectionMappingWords.test.ts",
			"src/components/Common/CreateWizards/CreateLeafUnitWizard.licenseCheck.test.tsx",
			"src/components/Common/CreateWizards/CreateLeafUnitWizard.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.licenseCheck.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.test.tsx",
			"src/components/Common/CreateWizards/CreateWizard.levelWords.test.tsx",
			"src/components/Common/CreateWizards/CreateWizardShell.test.tsx",
			"src/components/Common/CreateWizards/RefusedCreateShowsServerWords.test.tsx",
			"src/components/DataRetrieval/BoardInformationDisplay.test.tsx",
			"src/components/DataRetrievalWizards/BoardWizard.couldNotLoad.test.tsx",
			"src/components/DataRetrievalWizards/BoardWizard.test.tsx",
			"src/components/DataRetrievalWizards/DataRetrievalWizardRegistry.test.ts",
			"src/hooks/useCreateWizard.test.ts",
			"src/models/WorkTracking/WorkTrackingSystemConnection.authenticationMethodKeys.test.ts",
			"src/models/WorkTracking/nameOfTracker.test.ts",
			"src/modules/connections/connectionInItsForm.test.ts",
			"src/pages/Connections/Edit/EditConnection.couldNotLoad.test.tsx",
			"src/pages/Connections/Edit/EditConnection.fieldChange.test.tsx",
			"src/pages/Connections/Edit/EditConnection.hiddenTracker.test.tsx",
			"src/pages/Connections/Edit/EditConnection.refusedSave.test.tsx",
			"src/pages/Connections/Edit/connectionEntryPoints.test.tsx",
			"src/pages/Connections/Edit/kanbanAsCodeConnection.test.tsx",
			"src/pages/Settings/Connections/AdditionalFieldsEditor.test.tsx",
			"src/services/UsageData/usageDataReporter.test.ts",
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
