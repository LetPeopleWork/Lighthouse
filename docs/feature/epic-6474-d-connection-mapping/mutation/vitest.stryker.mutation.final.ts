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
		// sees only the specs covering the files feature D final changed.
		include: [
			"src/components/Common/OnboardingStepper/*.test.ts*",
			"src/models/Mapping/mappedTypes.test.ts",
			"src/models/Levels/*.test.ts",
			"src/components/Common/WorkItemTypes/WorkItemTypesComponent.mapping.test.tsx",
			"src/components/Common/BaseSettings/GeneralSettingsComponent.test.tsx",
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
