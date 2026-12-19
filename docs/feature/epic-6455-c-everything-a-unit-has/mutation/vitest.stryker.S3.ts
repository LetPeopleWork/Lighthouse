// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.S3.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/components/Common/DataOverviewTable/DeliveriesChips*.test.tsx",
			"src/components/Common/DataOverviewTable/DataOverviewTable.reportsAndDeliveries.test.tsx",
			"src/components/Common/Forecasts/CannotForecastTooltip*.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection*.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/useDeliveryManagement.test.ts",
			"src/pages/Portfolios/Detail/UpperUnitDeliveryView*.test.tsx",
			"src/pages/Units/Detail/UpperUnitFeatureList.datesAndProgress.test.tsx",
			"src/services/Api/DeliveryService.test.ts",
		],
		exclude: ["**/node_modules/**", "**/dist/**", "**/.stryker-tmp*/**", "**/StrykerOutput/**"],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
