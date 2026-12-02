// @ts-nocheck
// A plain object rather than defineConfig: this file lives outside Lighthouse.Frontend, where "vitest/config"
// does not resolve. Stryker runs from Lighthouse.Frontend, which is the root every relative path here means.
export default {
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
		// Stryker reruns the covering specs per mutant; sweeping the whole suite OOMs the node heap, so the run
		// sees only the specs covering the files feature D S2 changed.
		include: [
			"src/pages/Settings/Organization/ConnectionMappingTab.test.tsx",
			"src/pages/Settings/Organization/CopyMappingDialog.test.tsx",
			"src/pages/Settings/Organization/organizationTabs.test.tsx",
			"src/pages/Settings/settingsAreas.test.tsx",
			"src/services/Api/ConnectionMappingService.test.ts",
			"src/pages/Settings/Organization/connectionMappingWords.test.ts",
			"src/pages/Settings/Organization/AddItemTypeDialog.test.tsx",
			"src/pages/Settings/Organization/RemoveItemTypeDialog.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingTab.states.test.tsx",
			"src/pages/Settings/Organization/ConnectionMappingLevels.test.ts",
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
};
