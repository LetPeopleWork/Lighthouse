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
			"src/modules/organisation/itemTypesAndDefaults.test.ts",
			"src/modules/organisation/refusedChange.test.ts",
			"src/modules/organisation/mappings/connectionMappingOperations.test.ts",
			"src/modules/organisation/mappings/levelDefaultsOperations.test.ts",
			"src/modules/connections/reads/connectionFromAnswer.test.ts",
			"src/modules/connections/boardsAndChoices.test.ts",
			"src/modules/connections/connectionList.test.ts",
			"src/modules/connections/fieldsAndMappings.test.ts",
			"src/services/Api/connectionAnswers.test.ts",
			"src/services/Api/levelNumbers.test.ts",
			"src/models/Mapping/mappedTypes.test.ts",
			"src/hooks/useConnectionMapping.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.itemTypesStep.test.tsx",
			"src/components/Common/WorkItemTypes/WorkItemTypesComponent.mapping.test.tsx",
			"src/pages/Settings/Organization/RemoveItemTypeDialog.test.tsx",
			"src/pages/Settings/Organization/RemoveItemTypeDialog.couldNotLoad.test.tsx",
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
