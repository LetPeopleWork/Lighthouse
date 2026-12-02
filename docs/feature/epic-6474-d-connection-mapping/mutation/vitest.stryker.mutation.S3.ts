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
		// sees only the specs covering the files feature D S3 changed.
		include: [
			"src/components/Common/WorkItemTypes/*.test.ts*",
			"src/hooks/useMappedTypesOnConnectionChange.test.ts",
			"src/hooks/useConnectionMapping.test.tsx",
			"src/hooks/useCreateWizard.test.ts",
			"src/hooks/useModifySettings*.test.ts",
			"src/hooks/usePageFreshQuery.test.tsx",
			"src/components/Common/BaseSettings/GeneralSettingsComponent.test.tsx",
			"src/components/Common/CreateWizards/*.test.tsx",
			"src/components/Common/Team/ModifyTeamSettings.test.tsx",
			"src/components/Common/ProjectSettings/ModifyProjectSettings.test.tsx",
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
