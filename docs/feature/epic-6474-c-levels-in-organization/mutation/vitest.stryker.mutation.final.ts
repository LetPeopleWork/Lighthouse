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
		// sees only the specs covering the lines feature C's final cross-slice refactor changed.
		include: [
			"src/pages/Settings/Organization/LevelsBox.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.ready.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.renaming.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.removeLevel.test.tsx",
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
