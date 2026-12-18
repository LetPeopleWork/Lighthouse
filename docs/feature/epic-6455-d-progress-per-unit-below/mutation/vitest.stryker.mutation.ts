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
		// Stryker's coverage runs the whole suite per mutant; sweeping all 282 files OOMs the
		// node heap, so the mutation run sees only the specs covering the mutated files (Story 6920).
		include: [
			"src/models/Feature.test.ts",
			"src/models/Feature.decode.test.ts",
			"src/components/Common/FeatureListDataGrid/FeatureProgressIndicator.test.tsx",
			"src/components/Common/ProgressIndicator/ProgressTitle.test.tsx",
			"src/pages/Units/Detail/UpperUnitFeatureList.anyLevel.test.tsx",
			"src/pages/Units/Detail/UpperUnitFeatureList.datesAndProgress.test.tsx",
			"src/pages/Units/Detail/UpperUnitFeatureList.oneList.test.tsx",
			"src/pages/Units/Detail/UpperUnitFeatureList.test.tsx",
			"src/pages/Units/Detail/UpperUnitFeatureList.unitsBelow.test.tsx",
			"src/pages/Units/Detail/UpperUnitFeatureList.withoutParent.test.tsx",
			"src/pages/Teams/Detail/LeafUnitFeatureList.oneList.test.tsx",
			"src/pages/Teams/Detail/LeafUnitFeatureList.rows.test.tsx",
			"src/pages/Teams/Detail/LeafUnitFeatureList.test.tsx",
			"src/pages/Teams/Detail/LeafUnitFeaturesView.test.tsx",
			"src/pages/Portfolios/Detail/UpperUnitDetail.itemsWord.test.tsx",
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
