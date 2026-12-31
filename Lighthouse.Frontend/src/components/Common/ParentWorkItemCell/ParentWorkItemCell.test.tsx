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

const NOBODY_KNOWN = new Map<string, ParentWorkItem>();

const parentsKnown = (parent: ParentWorkItem) =>
	new Map([[parent.referenceId, parent]]);

const theItem = {
	referenceId: "NEON-12",
	url: "https://tracker.example.com/browse/NEON-12",
	parentWorkItemReference: "MOSS-3",
};

const itsNeighbour = {
	referenceId: "NEON-13",
	url: "https://tracker.example.com/browse/NEON-13",
	parentWorkItemReference: "FERN-5",
};

const theParentsHeld = [aFeature({ referenceId: "FERN-5", name: "Fern bed" })];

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

const inTheItemsDialog = (item: Partial<typeof theItem> = {}) => {
	const items = [aWorkItem({ ...theItem, ...item }), aWorkItem(itsNeighbour)];
	const { columns } = contextGridLayout("workDistribution", items, {
		getTerm: (key) => key,
		parentReferences: ["FERN-5", "MOSS-3"],
	});
	return items.map((item) => (
		<div key={item.id}>{cellOf(columns, "parent", item)}</div>
	));
};

const inTheReport = (item: Partial<typeof theItem> = {}) => (
	<ItemListTable
		unit={{ level: 1, number: 7 }}
		list={{ columns: ["parent"], orderBy: "name", descending: false }}
		behind={
			{
				viewData: {
					items: [aWorkItem({ ...theItem, ...item }), aWorkItem(itsNeighbour)],
				},
			} as unknown as Parameters<typeof ItemListTable>[0]["behind"]
		}
		fields={{ fields: [], isPending: false, isFailed: false }}
	/>
);

const showEverywhere = (places: Record<string, ReactNode>) => {
	const featureService = createMockFeatureService();
	vi.mocked(featureService.getFeaturesByReferences).mockResolvedValue(
		theParentsHeld,
	);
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

// The neighbour's parent has its name only once the parents are answered, so from then on the other is truly unknown.
const theParentsAreAnsweredIn = (place: string) =>
	within(screen.getByTestId(place)).findByText("FERN-5: Fern bed");

const theReferenceIn = (place: string) =>
	within(screen.getByTestId(place)).getByText("MOSS-3");

const whereTheReferenceLeads = (place: string) =>
	theReferenceIn(place).closest("a")?.getAttribute("href") ?? "plain text";

const opensInANewTab = (link: Element | null) => {
	expect(link).toHaveAttribute("target", "_blank");
	expect(link).toHaveAttribute("rel", "noopener noreferrer");
};

describe("The parent of an item", () => {
	it("is a link to the tracker wherever only its reference is known", async () => {
		const places = {
			"Feature list": inTheFeatureList(),
			"Refinement list": inTheRefinementList(),
			"Items dialog": inTheItemsDialog(),
			Report: inTheReport(),
		};

		showEverywhere(places);
		await theParentsAreAnsweredIn("Items dialog");
		await theParentsAreAnsweredIn("Report");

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
		opensInANewTab(theReferenceIn("Feature list").closest("a"));
	});

	it.each([
		{ link: "is missing", url: "" },
		{
			link: "does not end with the item's reference",
			url: "https://tracker.example.com/browse/NEON-12/details",
		},
	])(
		"is plain text when only its reference is known and the item's link $link",
		({ url }) => {
			render(inTheFeatureList({ url }));

			// A link without an address has no link role but still looks like one, so the element is checked.
			expect(screen.getByText("MOSS-3").closest("a")).toBeNull();
		},
	);

	it("keeps its name and its own link when it is known", () => {
		render(
			inTheFeatureList(
				{},
				parentsKnown({
					referenceId: "MOSS-3",
					name: "Moss garden",
					url: "https://elsewhere.example.com/moss-garden",
				}),
			),
		);

		const link = screen.getByText("MOSS-3: Moss garden");
		expect(link).toHaveAttribute(
			"href",
			"https://elsewhere.example.com/moss-garden",
		);
		opensInANewTab(link);
	});

	it("is its name as plain text when it is known without an address", () => {
		render(
			inTheFeatureList(
				{},
				parentsKnown({ referenceId: "MOSS-3", name: "Moss garden", url: "" }),
			),
		);

		expect(screen.getByText("MOSS-3: Moss garden").closest("a")).toBeNull();
	});

	it("is a muted 'No Parent' without a link wherever the item has none", () => {
		const without = { parentWorkItemReference: "" };
		showEverywhere({
			"Feature list": inTheFeatureList(without),
			"Items dialog": inTheItemsDialog(without),
			Report: inTheReport(without),
		});

		for (const place of ["Feature list", "Items dialog", "Report"]) {
			const text = within(screen.getByTestId(place)).getByText("No Parent");
			expect(text, place).toHaveStyle({ color: "rgba(0, 0, 0, 0.6)" });
			expect(text.closest("a"), place).toBeNull();
		}
	});

	it("reads 'No Parent' without a reference, even when a known parent has none either", () => {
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
