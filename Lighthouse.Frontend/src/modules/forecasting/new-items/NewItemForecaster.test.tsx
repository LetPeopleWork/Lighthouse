import { fireEvent, render, screen } from "@testing-library/react";
import dayjs from "dayjs";
import { beforeEach, describe, expect, it, vi } from "vitest";
import NewItemForecaster from "./NewItemForecaster";

vi.mock("../../../components/Common/ItemListManager/ItemListManager", () => ({
	default: ({
		onAddItem,
		suggestions,
	}: {
		onAddItem: (item: string) => void;
		suggestions: string[];
	}) =>
		suggestions.map((suggestion) => (
			<button
				key={suggestion}
				type="button"
				onClick={() => onAddItem(suggestion)}
			>
				Add {suggestion}
			</button>
		)),
}));

describe("NewItemForecaster", () => {
	const onWorkItemTypesChange = vi.fn();
	const today = dayjs();
	const showTheForm = ({
		startDate = today.subtract(30, "day"),
		targetDate = today.add(30, "day"),
	} = {}) =>
		render(
			<NewItemForecaster
				newItemForecastResult={null}
				startDate={startDate}
				endDate={today}
				targetDate={targetDate}
				selectedWorkItemTypes={["User Story"]}
				onStartDateChange={vi.fn()}
				onEndDateChange={vi.fn()}
				onTargetDateChange={vi.fn()}
				onWorkItemTypesChange={onWorkItemTypesChange}
				workItemTypes={["User Story", "Bug"]}
			/>,
		);

	beforeEach(() => {
		vi.clearAllMocks();
	});

	it("has a section each for the history, the target and the types", () => {
		showTheForm();

		expect(
			screen.getAllByRole("heading").map(({ textContent }) => textContent),
		).toEqual(["Historical Data", "Target Date", "Work Item Types"]);
	});

	it.each([
		["in order", {}, []],
		[
			"with a history that starts after its end",
			{ startDate: today.add(1, "day") },
			["From", "To"],
		],
		[
			"with a target before the end of the history",
			{ targetDate: today.subtract(1, "day") },
			["To", "Target Date"],
		],
	])("marks the days that do not fit together, %s", (_days, days, marked) => {
		showTheForm(days);

		expect(
			["From", "To", "Target Date"].filter(
				(name) =>
					screen.getByRole("group", { name }).getAttribute("aria-invalid") ===
					"true",
			),
		).toEqual(marked);
	});

	it("does not select the same work item type twice", () => {
		showTheForm();

		fireEvent.click(screen.getByRole("button", { name: "Add User Story" }));
		expect(onWorkItemTypesChange).not.toHaveBeenCalled();

		fireEvent.click(screen.getByRole("button", { name: "Add Bug" }));
		expect(onWorkItemTypesChange.mock.calls).toEqual([[["User Story", "Bug"]]]);
	});
});
