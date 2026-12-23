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
			"src/pages/Settings/ApiKeys/ApiKeyScopeTargets.test.tsx",
			"src/pages/Settings/ApiKeys/ApiKeysSettings.test.tsx",
			"src/pages/Settings/ApiKeys/CreateApiKeyDialogScopeOptions.test.tsx",
			"src/pages/Settings/ApiKeys/CreateApiKeyDialogScope_RbacOff.test.tsx",
			"src/pages/Settings/ApiKeys/F_FE_1_CreateApiKeyDialogScope.test.tsx",
			"src/pages/Settings/ApiKeys/F_FE_2_ApiKeyListScopesColumn.test.tsx",
			"src/pages/Settings/ApiKeys/ScopeChip.test.tsx",
			"src/pages/Settings/ApiKeys/ScopeRowList.rules.test.ts",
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
