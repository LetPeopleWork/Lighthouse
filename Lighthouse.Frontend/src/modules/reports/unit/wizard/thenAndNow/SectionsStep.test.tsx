import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	CHECKOUT,
	FOR_ONE_UNIT,
	renderTheStep,
	sectionsStep,
	theNumbersOf,
	thenAndNow,
	theSectionsTerminology,
} from "../../../../../tests/ReportSectionsTestKit";

vi.mock("../../../../../services/TerminologyContext", () => ({
	useTerminology: () => theSectionsTerminology(),
}));

describe("the Sections step", () => {
	it("locks every control while the wizard is busy", () => {
		const Step = sectionsStep.component;
		render(
			<Step
				owner={CHECKOUT}
				templates={FOR_ONE_UNIT}
				draft={thenAndNow.newDraft()}
				onChange={vi.fn()}
				notesInPdf="WITH_NAMES"
				onNotesInPdfChange={vi.fn()}
				disabled={true}
			/>,
		);

		const controls = [
			screen.getByRole("button", { name: "Add sections" }),
			screen.getByRole("button", { name: "Remove WIP" }),
			screen.getByRole("checkbox", { name: "Include notes in the PDF" }),
			screen.getByRole("checkbox", { name: "With author names" }),
			...screen.getAllByRole("button"),
			...screen.getAllByRole("checkbox"),
			screen.getByRole("textbox", { name: "Name" }),
		];
		expect(controls.filter((control) => !control.matches(":disabled"))).toEqual(
			[],
		);
	});

	it("takes a name of at most 200 characters", () => {
		renderTheStep();

		expect(screen.getByRole("textbox", { name: "Name" })).toHaveAttribute(
			"maxlength",
			"200",
		);
	});

	it("shows no empty group of numbers beside a metric that offers none", () => {
		renderTheStep(undefined, {
			...FOR_ONE_UNIT,
			templates: [
				{
					templateKey: "then-and-now",
					metrics: [{ key: "wip", numbers: [], startingNumbers: [] }],
				},
			],
		});

		expect(screen.getByRole("button", { name: "Remove WIP" })).toBeVisible();
		expect(theNumbersOf("WIP")).toBeNull();
	});
});
