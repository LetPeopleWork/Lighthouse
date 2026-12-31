// @ts-nocheck
import { defineConfig } from "vitest/config";
import { EXPECTED_TEST_FAILURE } from "./src/tests/ExpectedTestFailure.ts";

export default defineConfig({
	test: {
		globals: true,
		// A failure a test provokes on purpose is not a broken run; Stryker crashes on one it cannot print.
		onUnhandledError: (error) => error.name !== EXPECTED_TEST_FAILURE,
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
			"src/hooks/useLevelItemWords.test.tsx",
			"src/models/Levels/wordsOfLevel.test.ts",
			"src/models/WorkTracking/levelReach.test.ts",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.edit.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.featureListAndRuleFields.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.licenceNeverKnown.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.loadsOnce.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.neverAGuess.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.rulebased.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.sourceBinding.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.sourceValidation.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryCreateModal.westOfUtc.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryItemWordsNotRead.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.archive.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.beyondTheHorizon.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.likelihoodCopy.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.metrics.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.notes.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.overdue.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.provenance.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.publishRefused.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.sourceUnavailable.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.nameAndDate.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.optionList.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.picker.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.preview.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.previewFailure.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.publishForecast.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySourceTab.whyAndSearch.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryWordsOfTheLevel.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/timeline/DeliveryTimelineTab.test.tsx",
			"src/pages/Portfolios/Detail/Components/DeliveryGrid/useDeliveryItemWords.test.ts",
			"src/pages/Portfolios/Detail/UpperUnitDeliveryView.archive.test.tsx",
			"src/pages/Portfolios/Detail/UpperUnitDeliveryView.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.addLevel.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.addOnTop.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.frozenNotice.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.mappedOn.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.ready.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.removeLevel.test.tsx",
			"src/pages/Settings/Organization/LevelsBox.renaming.test.tsx",
			"src/tests/unitWordsRule.test.ts",
			"src/tests/unitWordsRuleForms.test.ts",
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
