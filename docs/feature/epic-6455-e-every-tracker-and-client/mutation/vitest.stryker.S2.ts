// @ts-nocheck
import { defineConfig } from "vitest/config";

// Copied to Lighthouse.Frontend/vitest.stryker.S4.ts for the run. Stryker reruns the suite per mutant,
// so it sees only the specs that cover the mutated files.
export default defineConfig({
	test: {
		globals: true,
		environment: "jsdom",
		setupFiles: ["./setupTests.ts"],
		env: { VITE_API_SERVICE_TYPE: "DEMO" },
		css: { modules: { classNameStrategy: "non-scoped" } },
		include: [
			"src/components/Common/CreateWizards/CreateLeafUnitWizard.licenseCheck.test.tsx",
			"src/components/Common/CreateWizards/CreateLeafUnitWizard.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.connectionsByPlace.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.licenseCheck.test.tsx",
			"src/components/Common/CreateWizards/CreateUpperUnitWizard.test.tsx",
			"src/components/Common/CreateWizards/CreateWizard.boardPicker.test.tsx",
			"src/components/Common/CreateWizards/CreateWizard.levelWords.test.tsx",
			"src/components/Common/CreateWizards/CreateWizardShell.test.tsx",
			"src/components/Common/CreateWizards/RefusedCreateShowsServerWords.test.tsx",
			"src/hooks/unitListsOwnChanges.test.tsx",
			"src/hooks/useCreateWizard.test.ts",
			"src/hooks/useTrackersFillingEveryLevel.test.tsx",
			"src/models/WorkTracking/levelReach.test.ts",
			"src/pages/Portfolios/Edit/EditUpperUnit.connectionsByPlace.test.tsx",
			"src/pages/Portfolios/Edit/EditUpperUnit.licenseCheck.test.tsx",
			"src/pages/Portfolios/Edit/EditUpperUnit.test.tsx",
			"src/services/Api/WorkTrackingSystemService.test.ts",
		],
		exclude: ["**/*.westOfUtc.test.*", "**/node_modules/**", "**/dist/**", "**/.stryker-tmp*/**", "**/StrykerOutput/**"],
		server: { deps: { inline: [/@mui\//, /react-transition-group/] } },
		pool: "threads",
		isolate: true,
	},
});
