import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { ComponentProps } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import ItemListTable from "./ItemListTable";

const { askAgain, askedForParents } = vi.hoisted(() => ({
	askAgain: vi.fn(),
	askedForParents: vi.fn(),
}));

vi.mock("../../../flow-metrics", () => ({ useAskAgain: () => askAgain }));

vi.mock("../../../../hooks/useLevelItemWords", () => ({
	useLevelItemWords: () => (level: number) => ({
		itemPlural: ["Work Items", "Features", "Initiatives"][level - 1],
	}),
}));

vi.mock(
	"../../../../components/Common/WorkItemsDialog/workItemColumns",
	async (original) => ({
		...(await original<object>()),
		ParentNameCell: (props: {
			parentReference: string;
			parentReferences: readonly string[];
		}) => {
			askedForParents(props.parentReferences);
			return <i>Name of {props.parentReference}</i>;
		},
	}),
);

const item = (id: number, members: object = {}) => ({
	id,
	name: `Item ${id}`,
	stateCategory: "Doing",
	workItemAge: id,
	...members,
});

type Behind = ComponentProps<typeof ItemListTable>["behind"];

const theList = ({
	columns = ["name"],
	items = [item(1)] as object[],
	viewData = {} as object | null,
	isIncomplete = false,
	isPending = false,
	hasNoSle = false,
	orderBy = "name",
	level = 1,
} = {}) =>
	render(
		<ItemListTable
			unit={{ level, number: 7 }}
			list={{ columns, orderBy, descending: orderBy !== "name" }}
			behind={
				{
					viewData: viewData && { items, ...viewData },
					isIncomplete,
					hasNoSle,
				} as unknown as Behind
			}
			fields={{ fields: [], isPending, isFailed: false }}
		/>,
	);

beforeEach(() => vi.clearAllMocks());

describe("The items behind a chart as a table", () => {
	it("name every parent, asked for once and in one order however the items stand", () => {
		theList({
			columns: ["name", "parent"],
			items: [
				item(1, { parentWorkItemReference: "PAY-9" }),
				item(2, { parentWorkItemReference: "PAY-10" }),
				item(3, { parentWorkItemReference: "PAY-9" }),
				item(4),
			],
		});

		expect(screen.getAllByText("Name of PAY-9")).toHaveLength(2);
		expect(askedForParents.mock.lastCall?.[0]).toEqual(["PAY-10", "PAY-9"]);
	});

	it.each([
		["Features", [item(1), item(2, { owningTeam: "" })]],
		["Work Items", [item(1), item(2)]],
	])("are counted as %s", (word, items) => {
		theList({ items });

		expect(
			screen.getByText(new RegExp(`^2 of 2 ${word}, by Name`)),
		).toBeInTheDocument();
	});

	it.each([
		[1, "No Work Items match"],
		[2, "No Features match"],
		[3, "No Initiatives match"],
	])(
		"are a line and no empty table where nothing matches, on level %i",
		(level, line) => {
			theList({ items: [], level });

			expect(screen.getByText(line)).toBeInTheDocument();
			expect(screen.queryByRole("table")).toBeNull();
		},
	);
});

describe("Features behind a chart of the lowest level", () => {
	it("keep their word where the reader may open none of them", () => {
		theList({
			items: [],
			viewData: { hiddenCount: 11, hiddenWord: "feature" },
		});

		expect(
			screen.getByText("No Features match, 11 not shown"),
		).toBeInTheDocument();
	});
});

describe("A list that is not there yet", () => {
	it.each([
		["the names of its fields are", { isPending: true }],
		["the items are", { viewData: null }],
	])("shows that it is on its way while %s", (_what, state) => {
		theList(state);

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText(/ of /)).toBeNull();
	});
});

describe("A list that shows the risk", () => {
	it("says that it could not be loaded, and asks again on Retry", async () => {
		theList({ columns: ["name", "sleRisk"], isIncomplete: true });

		expect(screen.getByText("Could not load.")).toBeInTheDocument();
		await userEvent.click(screen.getByRole("button", { name: "Retry" }));

		expect(askAgain).toHaveBeenCalledOnce();
	});

	it("stays when something else could not be loaded", () => {
		theList({
			columns: ["name", "sleRisk"],
			isIncomplete: true,
			viewData: {
				sleRiskColumn: {
					headerName: "Risk",
					riskFor: () => 86,
					labelFor: () => "86%",
				},
			},
		});

		expect(screen.getByRole("cell", { name: "86%" })).toBeInTheDocument();
	});
});

describe("A list by risk of a unit without an SLE", () => {
	it("shows no risk, and says that the oldest come first", () => {
		theList({
			columns: ["name", "sleRisk"],
			orderBy: "sleRisk",
			items: [item(1), item(2)],
			hasNoSle: true,
		});

		expect(screen.getAllByRole("columnheader")).toHaveLength(1);
		expect(screen.getAllByRole("cell")[0]).toHaveTextContent("Item 2");
		expect(
			screen.getByText("2 of 2 Work Items, highest Work Item Age first"),
		).toBeInTheDocument();
	});
});
