import { fireEvent, render, screen } from "@testing-library/react";
import dayjs from "dayjs";
import { beforeEach, describe, expect, it, vi } from "vitest";
import NewItemForecaster from "./NewItemForecaster";

vi.mock("../../../components/Common/ItemListManager/ItemListManager", () => ({
	default: ({
		items,
		onAddItem,
		onRemoveItem,
		suggestions,
	}: {
		items: string[];
		onAddItem: (item: string) => void;
		onRemoveItem: (item: string) => void;
		suggestions: string[];
	}) => (
		<>
			{suggestions.map((suggestion) => (
				<button
					key={suggestion}
					type="button"
					onClick={() => onAddItem(suggestion)}
				>
					Add {suggestion}
				</button>
			))}
			{items.map((item) => (
				<button key={item} type="button" onClick={() => onRemoveItem(item)}>
					Remove {item}
				</button>
			))}
		</>
	),
}));

vi.mock("../localeDateFormat", () => ({
	localeDateFormat: () => "DD.MM.YYYY",
}));

describe("NewItemForecaster", () => {
	const onWorkItemTypesChange = vi.fn();
	const today = dayjs();
	const showTheForm = ({
		startDate = today.subtract(30, "day"),
		endDate = today,
		targetDate = today.add(30, "day"),
		chosenTypes = ["User Story"],
	}: {
		startDate?: dayjs.Dayjs;
		endDate?: dayjs.Dayjs | null;
		targetDate?: dayjs.Dayjs;
		chosenTypes?: string[];
	} = {}) =>
		render(
			<NewItemForecaster
				newItemForecastResult={null}
				startDate={startDate}
				endDate={endDate}
				targetDate={targetDate}
				selectedWorkItemTypes={chosenTypes}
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
		[
			"with a target after today but before a later end",
			{ endDate: today.add(10, "day"), targetDate: today.add(5, "day") },
			["To", "Target Date"],
		],
		[
			"with a target before today and no end",
			{ endDate: null, targetDate: today.subtract(1, "day") },
			["Target Date"],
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

	it("writes a day in the order the reader's own dates have", () => {
		showTheForm({ targetDate: dayjs(new Date(2027, 1, 28)) });

		expect(
			screen.getByRole("group", { name: "Target Date" }).textContent,
		).toContain("28.02.2027");
	});

	it("does not select the same work item type twice", () => {
		showTheForm();

		fireEvent.click(screen.getByRole("button", { name: "Add User Story" }));
		expect(onWorkItemTypesChange).not.toHaveBeenCalled();

		fireEvent.click(screen.getByRole("button", { name: "Add Bug" }));
		expect(onWorkItemTypesChange.mock.calls).toEqual([[["User Story", "Bug"]]]);
	});

	it("removes one work item type and keeps the others", () => {
		showTheForm({ chosenTypes: ["User Story", "Bug", "Task"] });

		fireEvent.click(screen.getByRole("button", { name: "Remove Bug" }));

		expect(onWorkItemTypesChange.mock.calls).toEqual([
			[["User Story", "Task"]],
		]);
	});
});
