import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import type { IStateMapping } from "../../../models/Common/StateMapping";
import type { ICycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import CycleTimesEditor from "./CycleTimesEditor";

vi.mock("../../../hooks/useLicenseRestrictions");
const mockedUseLicenseRestrictions = vi.mocked(useLicenseRestrictions);

const term = vi.hoisted(() => ({ cycleTime: "Cycle Time" }));
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "cycleTime" ? term.cycleTime : key),
	}),
}));

const setPremium = (canUsePremiumFeatures: boolean) => {
	mockedUseLicenseRestrictions.mockReturnValue({
		status: "ready",
		canCreateTeam: true,
		canUpdateTeamData: true,
		canCreatePortfolio: true,
		canUpdatePortfolioData: true,
		licenseStatus: { hasLicense: true, isValid: true, canUsePremiumFeatures },
		maxTeamsWithoutPremium: 3,
		maxPortfoliosWithoutPremium: 1,
	});
};

const mapping: IStateMapping = { name: "Validation", states: ["Active"] };

const renderEditor = (
	cycleTimeDefinitions: ICycleTimeDefinition[],
	onChange = vi.fn(),
) => {
	render(
		<CycleTimesEditor
			cycleTimeDefinitions={cycleTimeDefinitions}
			toDoStates={["New"]}
			doingStates={["Active"]}
			doneStates={["Done"]}
			stateMappings={[mapping]}
			onChange={onChange}
		/>,
	);
	return onChange;
};

const definition = (
	overrides: Partial<ICycleTimeDefinition> = {},
): ICycleTimeDefinition => ({
	id: 0,
	name: "Active to Done",
	startState: "Active",
	endState: "Done",
	...overrides,
});

describe("CycleTimesEditor", () => {
	beforeEach(() => {
		setPremium(true);
		term.cycleTime = "Cycle Time";
	});

	it("calls the measure by the organisation's own word everywhere, and builds no plural from it", () => {
		term.cycleTime = "Lead Time";
		renderEditor([
			definition({ name: "" }),
			definition({ id: 1, name: "Twice" }),
			definition({ id: 2, name: "Twice" }),
		]);

		expect(screen.getByText("Lead Time")).toBeInTheDocument();
		expect(
			screen.getByText(
				/^The default Lead Time measures the full started-to-closed duration\. Add a named Lead Time to measure a sub-window of the workflow — pick/,
			),
		).toBeInTheDocument();
		expect(screen.getByText("Default Lead Time")).toBeInTheDocument();
		expect(
			screen.getByRole("button", { name: "Add Lead Time" }),
		).toBeInTheDocument();
		expect(
			screen.getByRole("button", { name: "Delete Lead Time 1" }),
		).toBeInTheDocument();
		expect(
			screen.getByText("A Lead Time name is required."),
		).toBeInTheDocument();
		expect(
			screen.getAllByText("Duplicate Lead Time name 'Twice'."),
		).toHaveLength(2);
		expect(document.body.textContent).not.toMatch(/cycle time/i);
	});

	it("renders nothing for a non-premium user", () => {
		setPremium(false);
		renderEditor([definition()]);

		expect(screen.queryByText("Cycle Time")).not.toBeInTheDocument();
	});

	it("offers the workflow as the charts show it, a mapping's name in place of its states, in a boundary picker", async () => {
		renderEditor([definition({ startState: "", endState: "" })]);

		await userEvent.click(
			screen.getByRole("combobox", { name: /start state/i }),
		);

		const options = screen
			.getByRole("listbox")
			.querySelectorAll('[role="option"]');
		expect(Array.from(options).map((option) => option.textContent)).toEqual([
			"New",
			"Validation",
			"Done",
		]);
	});

	it("does not offer a mapping that has a name but no states yet", async () => {
		render(
			<CycleTimesEditor
				cycleTimeDefinitions={[definition({ startState: "", endState: "" })]}
				toDoStates={["New"]}
				doingStates={["Active"]}
				doneStates={["Done"]}
				stateMappings={[mapping, { name: "Half Done", states: [] }]}
				onChange={vi.fn()}
			/>,
		);

		await userEvent.click(
			screen.getByRole("combobox", { name: /start state/i }),
		);

		const options = screen
			.getByRole("listbox")
			.querySelectorAll('[role="option"]');
		expect(Array.from(options).map((option) => option.textContent)).toEqual([
			"New",
			"Validation",
			"Done",
		]);
	});

	it("offers the states of a mapping that has no name yet under their own names", async () => {
		render(
			<CycleTimesEditor
				cycleTimeDefinitions={[definition({ startState: "", endState: "" })]}
				toDoStates={["New"]}
				doingStates={["Active"]}
				doneStates={["Done"]}
				stateMappings={[{ name: "", states: ["Active"] }]}
				onChange={vi.fn()}
			/>,
		);

		await userEvent.click(
			screen.getByRole("combobox", { name: /start state/i }),
		);

		const options = screen
			.getByRole("listbox")
			.querySelectorAll('[role="option"]');
		expect(Array.from(options).map((option) => option.textContent)).toEqual([
			"New",
			"Active",
			"Done",
		]);
	});

	it("appends a blank definition when Add Cycle Time is clicked", async () => {
		const onChange = renderEditor([]);

		await userEvent.click(
			screen.getByRole("button", { name: "Add Cycle Time" }),
		);

		expect(onChange).toHaveBeenCalledWith([
			expect.objectContaining({ name: "", startState: "", endState: "" }),
		]);
	});

	it("threads an edited name through onChange", () => {
		const onChange = renderEditor([definition()]);

		fireEvent.change(screen.getByRole("textbox", { name: "Name" }), {
			target: { value: "Renamed" },
		});

		expect(onChange).toHaveBeenCalledWith([
			expect.objectContaining({ name: "Renamed" }),
		]);
	});

	it("surfaces an inline error when the end state is not after the start state", () => {
		renderEditor([definition({ startState: "Done", endState: "Active" })]);

		expect(
			screen.getByText(
				"End state must come after the start state in the workflow",
			),
		).toBeInTheDocument();
	});

	it("looks past blanks and capitals when it checks a name", () => {
		renderEditor([
			definition({ name: "Same" }),
			definition({ name: " same ", startState: "New" }),
			definition({ name: "  " }),
		]);

		expect(
			screen.getByText("Duplicate Cycle Time name 'Same'."),
		).toBeInTheDocument();
		expect(
			screen.getByText("Duplicate Cycle Time name 'same'."),
		).toBeInTheDocument();
		expect(
			screen.getByText("A Cycle Time name is required."),
		).toBeInTheDocument();
	});

	it("removes a definition when its delete button is clicked", async () => {
		const onChange = renderEditor([
			definition({ name: "Keep" }),
			definition({ name: "Drop" }),
		]);

		const deleteButtons = screen.getAllByRole("button", {
			name: /delete cycle time/i,
		});
		await userEvent.click(deleteButtons[1]);

		expect(onChange).toHaveBeenCalledWith([
			expect.objectContaining({ name: "Keep" }),
		]);
	});

	it("shows the read-only default cycle time chip when premium", () => {
		renderEditor([]);

		expect(
			within(screen.getByText("Cycle Time").closest("div") as HTMLElement),
		).toBeTruthy();
		expect(screen.getByText("Default Cycle Time")).toBeInTheDocument();
	});
});
