import { render, screen, within } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { ParentWorkItem } from "../../../hooks/useParentWorkItems";
import ItemListTable from "../../../modules/reports/unit/metricsReport/ItemListTable";
import { createRefinementColumns } from "../../../pages/Teams/Detail/Refinement/refinementColumns";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockFeatureService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import { aFeature, aWorkItem } from "../../../tests/WorkItemsDialogTestKit";
import type { DataGridColumn } from "../DataGrid/types";
import { createParentColumn } from "../FeatureListDataGrid/columns";
import { contextGridLayout } from "../WorkItemsDialog/workItemColumns";
import { parentWorkItemText } from "./ParentWorkItemCell";

vi.mock("../../../modules/flow-metrics", () => ({
	useAskAgain: () => () => undefined,
}));

vi.mock("../../../hooks/useLevelItemWords", () => ({
	useLevelItemWords: () => () => ({ itemPlural: "Work Items" }),
}));

const NOBODY_KNOWN = new Map<string, ParentWorkItem>();

const parentsKnown = (parent: ParentWorkItem) =>
	new Map([[parent.referenceId, parent]]);

const theItem = {
	referenceId: "NEON-12",
	url: "https://tracker.example.com/browse/NEON-12",
	parentWorkItemReference: "MOSS-3",
};

const cellOf = <Row extends object>(
	columns: readonly DataGridColumn<Row>[],
	field: string,
	row: object,
): ReactNode =>
	columns
		.find((column) => column.field === field)
		?.renderCell?.({ row } as never);

const inTheFeatureList = (
	item: Partial<typeof theItem> = {},
	parents = NOBODY_KNOWN,
) =>
	cellOf(
		[createParentColumn(parents)],
		"parent",
		aFeature({ ...theItem, ...item }),
	);

const inTheRefinementList = () =>
	cellOf(
		createRefinementColumns({
			workItemTerm: "Work Item",
			parentMap: NOBODY_KNOWN,
			voteQuestion: { question: "Small enough?", tooltip: "" },
			stagesConfigured: false,
			numbersNeeded: false,
			votesBeingSent: new Set(),
			onVote: vi.fn(),
			onTakeBack: vi.fn(),
			onOpenVotes: vi.fn(),
		}),
		"parentReferenceId",
		{ ...theItem, parentReferenceId: theItem.parentWorkItemReference },
	);

const inTheItemsDialog = () => {
	const item = aWorkItem(theItem);
	const { columns } = contextGridLayout("workDistribution", [item], {
		getTerm: (key) => key,
		parentReferences: [theItem.parentWorkItemReference],
	});
	return cellOf(columns, "parent", item);
};

const inTheReport = () => (
	<ItemListTable
		unit={{ level: 1, number: 7 }}
		list={{ columns: ["parent"], orderBy: "name", descending: false }}
		behind={
			{ viewData: { items: [aWorkItem(theItem)] } } as unknown as Parameters<
				typeof ItemListTable
			>[0]["behind"]
		}
		fields={{ fields: [], isPending: false, isFailed: false }}
	/>
);

const showEverywhere = (places: Record<string, ReactNode>) => {
	const featureService = createMockFeatureService();
	vi.mocked(featureService.getFeaturesByReferences).mockResolvedValue([]);
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ featureService })}
		>
			{Object.entries(places).map(([place, parent]) => (
				<div key={place} data-testid={place}>
					{parent}
				</div>
			))}
		</ApiServiceContext.Provider>,
	);
};

const whereTheReferenceLeads = (place: string) =>
	within(screen.getByTestId(place))
		.getByText("MOSS-3")
		.closest("a")
		?.getAttribute("href") ?? "plain text";

describe("The parent of an item", () => {
	it("is a link to the tracker wherever only its reference is known", () => {
		const places = {
			"Feature list": inTheFeatureList(),
			"Refinement list": inTheRefinementList(),
			"Items dialog": inTheItemsDialog(),
			Report: inTheReport(),
		};

		showEverywhere(places);

		const address = "https://tracker.example.com/browse/MOSS-3";
		expect(
			Object.fromEntries(
				Object.keys(places).map((place) => [
					place,
					whereTheReferenceLeads(place),
				]),
			),
			"WHAT: the reference of an unknown parent does not lead to the parent in every place. WHY: the reference is all a reader has to open it. HOW: give the cell in each place the item's own link and reference.",
		).toEqual({
			"Feature list": address,
			"Refinement list": address,
			"Items dialog": address,
			Report: address,
		});
	});

	it("is plain text when only its reference is known and the item has no link", () => {
		render(inTheFeatureList({ url: "" }));

		expect(screen.getByText("MOSS-3")).toBeInTheDocument();
		expect(screen.queryByRole("link")).not.toBeInTheDocument();
	});

	it.each([
		{ name: "Moss garden", shown: "MOSS-3: Moss garden" },
		{ name: "", shown: "MOSS-3" },
	])(
		"is shown as '$shown' and keeps its own link when it is known",
		({ name, shown }) => {
			render(
				inTheFeatureList(
					{},
					parentsKnown({
						referenceId: "MOSS-3",
						name,
						url: "https://elsewhere.example.com/moss-garden",
					}),
				),
			);

			const link = screen.getByText(shown);
			expect(link).toHaveAttribute(
				"href",
				"https://elsewhere.example.com/moss-garden",
			);
			expect(link).toHaveAttribute("target", "_blank");
			expect(link).toHaveAttribute("rel", "noopener noreferrer");
		},
	);

	it.each(["", null, undefined])(
		"is a muted 'No Parent' without a link when the reference is %j",
		(parentWorkItemReference) => {
			render(
				inTheFeatureList({
					parentWorkItemReference: parentWorkItemReference as string,
				}),
			);

			expect(screen.getByText("No Parent")).toHaveStyle({
				color: "rgba(0, 0, 0, 0.6)",
			});
			expect(screen.queryByRole("link")).not.toBeInTheDocument();
		},
	);

	it("has the text 'No Parent' without a reference, whatever the map holds", () => {
		const parentMap = parentsKnown({
			referenceId: "",
			name: "Blank",
			url: "http://example.com/x",
		});

		expect(parentWorkItemText(null, parentMap)).toBe("No Parent");
		expect(parentWorkItemText(undefined, parentMap)).toBe("No Parent");
		expect(parentWorkItemText("", parentMap)).toBe("No Parent");
	});
});
