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
			"src/components/App/Header/TaskManagerIcon.test.tsx",
			"src/components/Common/Connections/OAuthAuthForm.test.tsx",
			"src/components/Common/Connections/ReconnectBanner.test.tsx",
			"src/components/Common/Connections/WriteConsentAlert.outcomes.test.tsx",
			"src/components/Common/Connections/WriteConsentAlert.test.tsx",
			"src/components/Common/Connections/WriteConsentAlert.trackerName.test.tsx",
			"src/hooks/useOAuthSignIn.test.ts",
			"src/modules/connections/signInAndHealth.test.ts",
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
