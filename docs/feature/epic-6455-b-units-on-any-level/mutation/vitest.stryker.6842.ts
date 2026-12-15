// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.6842.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/utils/forecast/outlookReasonLines.test.ts",
			"src/utils/forecast/cannotForecast.test.ts",
			"src/components/Common/FeatureListDataGrid/FeatureProgressIndicator.itemsBelow.test.tsx",
			"src/components/Common/FeatureListDataGrid/FeatureProgressIndicator.test.tsx",
			"src/pages/Portfolios/Detail/UpperUnitFeatureList.datesAndProgress.test.tsx",
			"src/components/Common/ProgressIndicator/ProgressIndicator.test.tsx",
			"src/components/Common/Forecasts/FeatureLikelihoodChip.test.tsx",
		],
		exclude: [
			"**/node_modules/**",
			"**/dist/**",
			"**/.stryker-tmp*/**",
			"**/StrykerOutput/**",
		],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
