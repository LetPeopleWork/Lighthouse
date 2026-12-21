// @ts-nocheck
import { defineConfig } from "vitest/config";

export default defineConfig({
	test: {
		globals: true,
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
			"src/components/Common/Connection/CreateConnectionWizard.itemTypesStep.test.tsx",
			"src/components/Common/Connection/CreateConnectionWizard.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.mappedOn.test.tsx",
			"src/components/Common/ConnectionMapping/LevelRow.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.test.tsx",
			"src/services/Api/ConnectionMappingService.test.ts",
			"src/services/Api/LevelService.test.ts",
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
