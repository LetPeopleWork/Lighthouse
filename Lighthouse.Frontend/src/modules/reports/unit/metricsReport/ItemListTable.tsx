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
	isFieldColumn,
	type ListColumn,
	type ListItem,
} from "../../../../components/Common/WorkItemsDialog/listColumns";
import {
	isFeatureRow,
	ParentNameCell,
} from "../../../../components/Common/WorkItemsDialog/workItemColumns";
import { useLevelItemWords } from "../../../../hooks/useLevelItemWords";
import { TEAM_LEVEL } from "../../../../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { useTerminology } from "../../../../services/TerminologyContext";
import {
	type BehindTheChart,
	type UnitKey,
	useAskAgain,
} from "../../../flow-metrics";
import {
	columnsAsDrawn,
	comparedAs,
	type ItemList,
	itemListOf,
	type ListSettings,
	listAsDrawn,
	listLineOf,
} from "./itemList";

const CELL_PADDING = 1;
const SENTENCE_COLUMNS: ReadonlySet<string> = new Set(["name", "parent"]);
const ON_PAPER_AND_SCREEN = {
	"& thead": { display: "table-header-group" },
	"& tr": { breakInside: "avoid" },
	"& td, & th": { px: CELL_PADDING },
};

/**
 * The words in a column are the user's own, of any length. A column is as wide as its longest word up to
 * an equal share of the table, and only a longer word is split, so the table never outgrows the page.
 * The columns that hold sentences are never narrower than their share and take the room the others leave,
 * wrapping between words.
 */
const widthsOf = (columnCount: number) => {
	const share = `calc(${100 / columnCount}cqw - ${CELL_PADDING * 16}px)`;
	return {
		sentences: { minWidth: share, overflowWrap: "anywhere" },
		other: { maxWidth: share, overflowWrap: "break-word" },
	};
};

/** Whether a list shows a field of the unit's own, whose name is then asked for. */
export const showsAField = (list: ListSettings | null | undefined): boolean =>
	list?.columns.some(isFieldColumn) ?? false;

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
				item={item}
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
	const widths = widthsOf(columns.length);
	const widthOf = (column: ListColumn) =>
		SENTENCE_COLUMNS.has(column.id) ? widths.sentences : widths.other;
	return (
		<Box sx={{ containerType: "inline-size" }}>
			<Table size="small" sx={ON_PAPER_AND_SCREEN}>
				<TableHead>
					<TableRow>
						{columns.map((column) => (
							<TableCell key={column.id}>
								<Box sx={widthOf(column)}>{column.header}</Box>
							</TableCell>
						))}
					</TableRow>
				</TableHead>
				<TableBody>
					{list.rows.map((item) => (
						<TableRow key={item.id}>
							{columns.map((column) => (
								<TableCell key={column.id}>
									<Box sx={widthOf(column)}>
										{cellOf(column, item, parentReferences)}
									</Box>
								</TableCell>
							))}
						</TableRow>
					))}
				</TableBody>
			</Table>
		</Box>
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
	const wordsOfLevel = useLevelItemWords();
	const askAgain = useAskAgain(unit);
	const { viewData, isIncomplete, hasNoSle } = behind;
	const drawn = listAsDrawn(list, hasNoSle);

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

	const { columns, order } = columnsAsDrawn(drawn, {
		getTerm,
		fields: fields.fields,
		fieldsFailed: fields.isFailed,
		sleRisk: viewData.sleRiskColumn,
	});
	const shown = itemListOf(viewData, drawn, order ? [order] : []);
	// Only on the lowest level do charts show items of another level too: the sizes of Features.
	const showsFeatures =
		unit.level === TEAM_LEVEL &&
		(viewData.hiddenWord === "feature" || viewData.items.some(isFeatureRow));
	const itemsWord = showsFeatures
		? getTerm(TERMINOLOGY_KEYS.FEATURES)
		: wordsOfLevel(unit.level).itemPlural;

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
						descending: drawn.descending,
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
