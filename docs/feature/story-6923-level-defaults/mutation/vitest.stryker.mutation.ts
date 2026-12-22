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
			"src/components/Common/Connection/ModifyConnectionSettings.mappingLink.test.tsx",
			"src/components/Common/Connection/whatASaveAsks.test.ts",
			"src/components/Common/ConnectionDefault/ConnectionDefaultFieldSelect.followedNone.test.tsx",
			"src/pages/Connections/Edit/EditConnection.fieldChange.test.tsx",
			"src/pages/Settings/Organization/LevelDefaultsBlock.editing.test.tsx",
			"src/pages/Settings/Organization/levelDefaultsEdit.edges.test.ts",
			"src/components/Common/Connection/ModifyConnectionSettings.test.tsx",
			"src/models/Settings/settingsAreas.test.ts",
			"src/pages/Common/AdvancedInputs/AdvancedInputs.connectionDefault.test.tsx",
			"src/pages/Common/AdvancedInputs/AdvancedInputs.parentSources.test.tsx",
			"src/pages/Connections/Edit/EditConnection.defaults.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingLevels.levelAddedLater.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingTab.states.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingTab.test.tsx",
			"src/pages/Settings/Organization/LevelDefaultsBlock.directionTips.test.tsx",
			"src/pages/Settings/Organization/LevelDefaultsBlock.test.tsx",
			"src/pages/Settings/Organization/levelDefaultsEdit.test.ts",
			"src/services/Api/ConnectionMappingService.test.ts",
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
