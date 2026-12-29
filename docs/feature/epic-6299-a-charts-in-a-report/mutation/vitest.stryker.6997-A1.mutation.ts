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
			"src/modules/reports/unit/wizard/ReportWizard.sectionPicker.test.tsx",
			"src/modules/reports/unit/wizard/notesInPdf.test.ts",
			"src/modules/reports/unit/wizard/reportRefusalCopy.test.ts",
			"src/modules/reports/unit/wizard/reportTypes.test.ts",
			"src/modules/reports/unit/wizard/sections/SectionPicker.test.tsx",
			"src/modules/reports/unit/wizard/sections/SectionsStepOfAnyType.test.tsx",
			"src/modules/reports/unit/wizard/sections/newSectionId.test.ts",
			"src/modules/reports/unit/wizard/sections/sectionPickingLaws.test.ts",
			"src/modules/reports/unit/wizard/thenAndNow/SectionsStep.test.tsx",
			"src/modules/reports/unit/wizard/thenAndNow/ThenAndNowSectionsWithoutCheckboxes.test.tsx",
			"src/modules/reports/unit/wizard/thenAndNow/sectionsDraft.test.ts",
			"src/modules/reports/unit/wizard/thenAndNow/thenAndNowDraft.test.ts",
			"src/modules/reports/unit/ReportArrivalsNumbers.test.tsx",
			"src/modules/reports/unit/ReportSectionOrder.test.tsx",
			"src/modules/reports/unit/ReportSections.test.tsx",
			"src/modules/reports/unit/ReportView.editWizard.test.tsx",
			"src/modules/reports/unit/print/ReportPrintedNotes.test.tsx",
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
