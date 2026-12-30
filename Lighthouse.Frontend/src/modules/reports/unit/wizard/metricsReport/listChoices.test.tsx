import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ListSettings } from "../../metricsReport/itemList";
import ListChoices from "./listChoices";

const { useItemFields } = vi.hoisted(() => ({ useItemFields: vi.fn() }));

vi.mock("../../../../flow-metrics", () => ({ useItemFields }));

const theFieldsAre = (state: object) =>
	useItemFields.mockReturnValue({
		fields: [],
		isPending: false,
		isFailed: false,
		...state,
	});

const LIST: ListSettings = {
	columns: ["name", "field:12"],
	orderBy: "name",
	descending: false,
	first: 5,
};

const theChoices = ({
	list = LIST as ListSettings | null,
	showChart = true,
} = {}) => {
	const set = vi.fn();
	render(
		<ListChoices
			chart="throughput"
			offered={["name", "state"]}
			unit={{ level: 1, number: 7 }}
			showChart={showChart}
			list={list}
			set={set}
			disabled={false}
			getTerm={(key) => key}
		/>,
	);
	return set;
};

describe("The columns of a list while the names of the additional fields are asked for", () => {
	it.each([
		[
			"could not be loaded",
			{ isFailed: true },
			"Could not load the additional fields.",
		],
		[
			"are on their way",
			{ isPending: true },
			"Loading the additional fields...",
		],
	])(
		"says that they %s, and keeps a stored field through a change of the columns",
		async (_what, state, said) => {
			theFieldsAre(state);
			const set = theChoices();

			expect(screen.getByText(said)).toBeInTheDocument();
			await userEvent.click(screen.getByRole("combobox", { name: "Columns" }));
			await userEvent.click(screen.getByRole("option", { name: "State" }));

			expect(set.mock.lastCall?.[0].list.columns.toSorted()).toEqual([
				"field:12",
				"name",
				"state",
			]);
		},
	);

	it("says nothing about them once they are there, and shows the field by its name", () => {
		theFieldsAre({ fields: [{ id: 12, name: "Target Date" }] });
		theChoices();

		expect(screen.queryByText(/additional fields/)).toBeNull();
		expect(screen.getByRole("combobox", { name: "Columns" })).toHaveTextContent(
			"Name, Target Date",
		);
	});
});

describe("What a section shows", () => {
	beforeEach(() => theFieldsAre({}));

	it.each([
		["the chart alone", true, null, [true, false], [true, false]],
		["the list alone", false, LIST, [false, true], [false, true]],
		["both", true, LIST, [true, true], [false, false]],
	])(
		"never leaves neither: with %s",
		(_what, showChart, list, areChecked, areFixed) => {
			theChoices({ showChart, list });
			const boxes = ["Show chart", "Show list"].map((name) =>
				screen.getByRole<HTMLInputElement>("checkbox", { name }),
			);

			expect(boxes.map(({ checked }) => checked)).toEqual(areChecked);
			expect(boxes.map(({ disabled }) => disabled)).toEqual(areFixed);
		},
	);

	it.each([
		[0, true],
		[1, false],
		[500, false],
		[501, true],
	])("marks a count of %i rows as refused: %s", (first, isMarked) => {
		theChoices({ list: { ...LIST, first } });

		expect(screen.queryByText("1 to 500") !== null).toBe(isMarked);
	});

	it("goes from the first rows to all of them", async () => {
		const set = theChoices();

		await userEvent.click(screen.getByRole("radio", { name: "All" }));

		expect(set.mock.lastCall?.[0].list.first).toBeNull();
	});
});

describe("What is set in a list", () => {
	beforeEach(() => theFieldsAre({}));

	const ALL = { ...LIST, columns: ["name", "state"], first: null };

	it.each([
		["the order", "Z to A", LIST, { ...LIST, descending: true }],
		[
			"the order back",
			"A to Z",
			{ ...LIST, descending: true },
			{ ...LIST, descending: false },
		],
		["the first ten rows", "First", ALL, { ...ALL, first: 10 }],
	])("is %s, by picking %s", async (_what, choice, list, expected) => {
		const set = theChoices({ list });
		const radio = screen.getByRole("radio", { name: choice });
		expect(radio).not.toBeChecked();

		await userEvent.click(radio);

		expect(set).toHaveBeenLastCalledWith({ list: expected });
	});

	it.each([
		["A to Z", "First", LIST],
		["Z to A", "All", { ...ALL, descending: true }],
	])("reads %s and %s where it is stored so", (order, rows, list) => {
		theChoices({ list });

		expect(screen.getByRole("radio", { name: order })).toBeChecked();
		expect(screen.getByRole("radio", { name: rows })).toBeChecked();
		expect(screen.getByRole("radiogroup", { name: "Show" })).toBeVisible();
		expect(
			screen.queryByRole("spinbutton", { name: "Number of rows" }) !== null,
		).toBe(rows === "First");
	});

	it("is the column it is ordered by", async () => {
		const set = theChoices({ list: ALL });

		await userEvent.click(screen.getByRole("combobox", { name: "Order by" }));
		await userEvent.click(screen.getByRole("option", { name: "State" }));

		expect(set).toHaveBeenLastCalledWith({
			list: { ...ALL, orderBy: "state" },
		});
	});

	it("is no order to read where the column it was ordered by is gone", () => {
		theChoices({ list: { ...ALL, orderBy: "field:99" } });

		expect(
			screen.getByRole("combobox", { name: "Order by" }),
		).not.toHaveTextContent(/Name|State/);
		expect(
			screen.getByRole("radio", { name: "Low to high, A to Z" }),
		).toBeChecked();
	});

	it("keeps its last column", async () => {
		const set = theChoices({ list: { ...LIST, columns: ["name"] } });

		await userEvent.click(screen.getByRole("combobox", { name: "Columns" }));
		await userEvent.click(screen.getByRole("option", { name: "Name" }));

		expect(set).not.toHaveBeenCalled();
	});

	it("is the count of rows as it is typed", async () => {
		const set = theChoices();
		const count = screen.getByRole("spinbutton", { name: "Number of rows" });
		expect(count).toHaveValue(5);

		await userEvent.type(count, "0");

		expect(set).toHaveBeenLastCalledWith({ list: { ...LIST, first: 50 } });
	});

	it("is whether the chart is shown beside it", async () => {
		const set = theChoices();

		await userEvent.click(screen.getByRole("checkbox", { name: "Show chart" }));

		expect(set).toHaveBeenLastCalledWith({ showChart: false });
	});
});
