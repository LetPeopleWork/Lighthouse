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
			"src/components/App/Header/TaskManager/ActivitySection.test.tsx",
			"src/components/App/Header/TaskManagerIcon.cancelAll.test.tsx",
			"src/components/App/Header/TaskManagerIcon.test.tsx",
			"src/components/Common/CreateWizards/CreateLeafUnitWizard.licenseCheck.test.tsx",
			"src/components/Common/CreateWizards/CreateLeafUnitWizard.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.connectionsByPlace.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.licenseCheck.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.test.tsx",
			"src/components/Common/CreateWizards/CreateWizard.levelWords.test.tsx",
			"src/components/Common/CreateWizards/CreateWizardShell.test.tsx",
			"src/components/Common/FeatureListDataGrid/FeatureMoveMenu.test.tsx",
			"src/components/Common/ProjectSettings/ModifyUpperUnitSettings.sizeNote.test.tsx",
			"src/components/Common/ProjectSettings/UnitSizeNote.levelWords.test.tsx",
			"src/components/Common/ProjectSettings/UnitSizeNote.test.tsx",
			"src/components/Common/WorkItemTypes/WorkItemTypesComponent.mapping.test.tsx",
			"src/hooks/useItemWarningTerms.test.ts",
			"src/models/Levels/freeUpdateLimit.test.ts",
			"src/models/Levels/wordsOfLevel.test.ts",
			"src/modules/reports/all/BulkResult.levelWords.test.tsx",
			"src/modules/reports/all/BulkResult.test.ts",
			"src/modules/reports/all/NoPdfDialog.test.tsx",
			"src/modules/reports/all/OwnerStep.test.tsx",
			"src/modules/reports/unit/ReportList.test.tsx",
			"src/modules/reports/unit/ReportsTab.access.test.tsx",
			"src/modules/reports/unit/ReportsTab.createWizard.test.tsx",
			"src/modules/reports/unit/ReportsTab.exportPdf.test.tsx",
			"src/modules/reports/unit/ReportsTab.test.tsx",
			"src/modules/reports/unit/print/reportPrintRoutes.test.tsx",
			"src/modules/reports/unit/wizard/ReportWizard.sectionPicker.test.tsx",
			"src/modules/reports/unit/wizard/reportRefusalCopy.test.ts",
			"src/pages/Settings/Organization/ConnectionMappingLevels.levelAddedLater.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingTab.states.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingTab.test.tsx",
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
