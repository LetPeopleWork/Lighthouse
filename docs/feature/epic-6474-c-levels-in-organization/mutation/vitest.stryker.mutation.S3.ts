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
		// sees only the specs covering the files feature C S3 changed.
		include: [
			"src/pages/Settings/Organization/RenameLevelDialog.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.ready.test.tsx",
			"src/components/TerminologyConfiguration.test.tsx",
			"src/services/Api/LevelService.test.ts",
			"src/pages/Settings/Organization/RenameLevelDialog.fields.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.renaming.test.tsx",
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
