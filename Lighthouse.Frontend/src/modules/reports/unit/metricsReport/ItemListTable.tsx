import {
	Box,
	Button,
	CircularProgress,
	Link,
	Table,
	TableBody,
	TableCell,
	TableHead,
	TableRow,
	Typography,
} from "@mui/material";
import type React from "react";
import {
	type ListColumn,
	type ListItem,
	listColumnsOf,
} from "../../../../components/Common/WorkItemsDialog/listColumns";
import {
	isFeatureRow,
	ParentNameCell,
} from "../../../../components/Common/WorkItemsDialog/workItemColumns";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { useTerminology } from "../../../../services/TerminologyContext";
import {
	type BehindTheChart,
	type UnitKey,
	useAskAgain,
} from "../../../flow-metrics";
import {
	comparedAs,
	type ItemList,
	itemListOf,
	type ListSettings,
	listLineOf,
} from "./itemList";

const ON_PAPER_AND_SCREEN = {
	"& thead": { display: "table-header-group" },
	"& tr": { breakInside: "avoid" },
	"& td, & th": { overflowWrap: "anywhere" },
};

/** Whether a list shows a field of the unit's own, whose name is then asked for. */
export const showsAField = (list: ListSettings | null | undefined): boolean =>
	list?.columns.some((column) => column.startsWith("field:")) ?? false;

const cellOf = (
	column: ListColumn,
	item: ListItem,
	parentReferences: readonly string[],
) => {
	if (column.id === "name" && item.url) {
		return (
			<Link href={item.url} target="_blank" rel="noopener noreferrer">
				{item.name}
			</Link>
		);
	}
	if (column.id === "parent" && item.parentWorkItemReference) {
		return (
			<ParentNameCell
				parentReference={item.parentWorkItemReference}
				parentReferences={parentReferences}
			/>
		);
	}
	return column.textOf(item);
};

const Rows: React.FC<{
	readonly list: ItemList;
	readonly columns: readonly ListColumn[];
}> = ({ list, columns }) => {
	const parentReferences = [
		...new Set(list.rows.flatMap((item) => item.parentWorkItemReference || [])),
	].sort((one, other) => one.localeCompare(other));
	return (
		<Table size="small" sx={ON_PAPER_AND_SCREEN}>
			<TableHead>
				<TableRow>
					{columns.map((column) => (
						<TableCell key={column.id}>{column.header}</TableCell>
					))}
				</TableRow>
			</TableHead>
			<TableBody>
				{list.rows.map((item) => (
					<TableRow key={item.id}>
						{columns.map((column) => (
							<TableCell key={column.id}>
								{cellOf(column, item, parentReferences)}
							</TableCell>
						))}
					</TableRow>
				))}
			</TableBody>
		</Table>
	);
};

interface ItemListTableProps {
	readonly unit: UnitKey;
	readonly list: ListSettings;
	readonly behind: BehindTheChart;
	readonly fields: {
		readonly fields: readonly { readonly id: number; readonly name: string }[];
		readonly isPending: boolean;
		readonly isFailed: boolean;
	};
}

/** The items behind a chart as a plain table, the same on the page and on paper. */
const ItemListTable: React.FC<ItemListTableProps> = ({
	unit,
	list,
	behind,
	fields,
}) => {
	const { getTerm } = useTerminology();
	const askAgain = useAskAgain(unit);
	const { viewData, isIncomplete } = behind;

	// A list that shows the risk says nothing without it, unlike the chart beside it.
	const lacksRisk =
		list.columns.includes("sleRisk") &&
		isIncomplete &&
		viewData?.sleRiskColumn === undefined;
	if (lacksRisk) {
		return (
			<Box>
				<Typography variant="body2" color="text.secondary">
					Could not load.
				</Typography>
				<Button size="small" onClick={askAgain}>
					Retry
				</Button>
			</Box>
		);
	}
	if (!viewData || fields.isPending) {
		return <CircularProgress size={24} />;
	}

	const columns = listColumnsOf(list.columns, {
		getTerm,
		fields: fields.fields,
		fieldsFailed: fields.isFailed,
		sleRisk: viewData.sleRiskColumn,
	});
	const shown = itemListOf(viewData, list, columns);
	const itemsWord = getTerm(
		viewData.items.some(isFeatureRow)
			? TERMINOLOGY_KEYS.FEATURES
			: TERMINOLOGY_KEYS.WORK_ITEMS,
	);
	const order = columns.find(({ id }) => id === list.orderBy);

	return (
		<Box>
			<Typography
				variant="body2"
				color="text.secondary"
				sx={{ breakAfter: "avoid" }}
			>
				{listLineOf(
					shown,
					order && {
						header: order.header,
						descending: list.descending,
						compares: comparedAs(viewData.items, order),
					},
					itemsWord,
				)}
			</Typography>
			{shown.rows.length > 0 && <Rows list={shown} columns={columns} />}
		</Box>
	);
};

export default ItemListTable;
