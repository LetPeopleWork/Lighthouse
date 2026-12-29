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
	const showTheForm = () =>
		render(
			<NewItemForecaster
				newItemForecastResult={null}
				startDate={dayjs().subtract(30, "day")}
				endDate={dayjs()}
				targetDate={dayjs().add(30, "day")}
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

	it("does not select the same work item type twice", () => {
		showTheForm();

		fireEvent.click(screen.getByRole("button", { name: "Add User Story" }));
		expect(onWorkItemTypesChange).not.toHaveBeenCalled();

		fireEvent.click(screen.getByRole("button", { name: "Add Bug" }));
		expect(onWorkItemTypesChange.mock.calls).toEqual([[["User Story", "Bug"]]]);
	});
});
