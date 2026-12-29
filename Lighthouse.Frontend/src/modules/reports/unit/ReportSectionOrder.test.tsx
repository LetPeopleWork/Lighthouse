import { act, fireEvent, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import {
	readingOf,
	renderThePdfOf,
	renderTheStep,
	theChange,
	theReport,
	theSectionsTerminology,
} from "../../../tests/ReportSectionsTestKit";
import type { IReport } from "../models/Report";

/**
 * The creator of a report puts its sections in the order they want: the wizard's step moves them up and down, by
 * mouse or keyboard, and says where a moved one now is; the report and its PDF follow that order.
 */

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => theSectionsTerminology(),
}));

/** The answered report with its sections saved in another order. */
const theReportInTheOrder = (...ids: string[]): IReport => {
	const report = theReport();
	return {
		...report,
		sections: ids.flatMap((id) =>
			report.sections.filter((section) => section.id === id),
		),
	};
};

const theButton = (name: string) => screen.getByRole("button", { name });

const press = (name: string) => fireEvent.click(theButton(name));

const theSpokenPlace = () => readingOf(screen.getByRole("status"));

/** The move buttons that cannot be pressed. */
const theDeadEnds = (): (string | null)[] =>
	screen
		.getAllByRole<HTMLButtonElement>("button", { name: /^Move / })
		.filter((button) => button.disabled)
		.map((button) => button.getAttribute("aria-label"));

describe("the order of the sections in the wizard", () => {
	it("cannot be moved past the first or the last one in the report", () => {
		renderTheStep();
		expect(theSpokenPlace()).toBe("");
		expect(theDeadEnds()).toEqual(["Move Lead Time up", "Move Arrivals down"]);

		press("Remove Arrivals");
		press("Move WIP up");
		press("Move WIP up");

		expect(theDeadEnds()).toEqual(["Move WIP up", "Move Work Item Age down"]);
	});

	it("keeps the keyboard on the pressed button, or hands it to the other one at either end", async () => {
		const user = userEvent.setup();
		renderTheStep();
		act(() => theButton("Move WIP up").focus());

		await user.keyboard("{Enter}");
		expect(theButton("Move WIP up")).toHaveFocus();

		await user.keyboard(" ");
		expect(theButton("Move WIP down")).toHaveFocus();

		await user.keyboard("{Enter}{Enter}{Enter}");
		expect(theButton("Move WIP down")).toHaveFocus();

		await user.keyboard("{Enter}");
		expect(theButton("Move WIP up")).toHaveFocus();
		expect(theSpokenPlace()).toBe("WIP is now 5 of 5");
	});
});

describe("the PDF of a report whose sections were moved", () => {
	it("draws the panels in that order, and names metrics in it within each group and in the warning", () => {
		renderThePdfOf(
			theReportInTheOrder(
				"arrivals",
				"wip",
				"throughput",
				"cycle-time",
				"work-item-age",
			),
		);

		expect(
			screen.getAllByRole("region").map((panel) => panel.textContent),
		).toEqual([
			expect.stringMatching(/^Arrivals/),
			expect.stringMatching(/^WIP/),
			expect.stringMatching(/^Throughput/),
			expect.stringMatching(/^Lead Time/),
		]);
		expect(theChange()).toBe(
			"Change Improved: Lead Time Got worse: Arrivals, Throughput Mixed: WIP",
		);
		expect(readingOf(document.querySelector("[data-report-summary]"))).toMatch(
			/Not shown, but got worse: WIP \(Average, Min\), Throughput \(Per day\)$/,
		);
	});
});
