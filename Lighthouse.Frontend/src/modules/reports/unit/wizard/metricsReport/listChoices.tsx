import {
	Checkbox,
	FormControl,
	FormControlLabel,
	FormLabel,
	InputLabel,
	ListItemText,
	MenuItem,
	Radio,
	RadioGroup,
	Select,
	Stack,
	TextField,
	Typography,
} from "@mui/material";
import type React from "react";
import { useId, useState } from "react";
import {
	fieldColumnIdOf,
	listColumnsOf,
} from "../../../../../components/Common/WorkItemsDialog/listColumns";
import { type UnitKey, useItemFields } from "../../../../flow-metrics";
import {
	isRowCount,
	type ListSettings,
	listWithColumns,
	MOST_ROWS,
	orderChoicesOf,
	startListOf,
} from "../../metricsReport/itemList";

const ROWS_AT_FIRST = 10;
const NO_DAYS = { from: "", to: "" };

interface ListChoicesProps {
	readonly chart: string;
	/** The columns the chart offers, additional fields aside. */
	readonly offered: readonly string[];
	/** Missing while the units are not picked yet, so no additional field can be asked for. */
	readonly unit?: UnitKey;
	readonly showChart: boolean;
	readonly list: ListSettings | null;
	readonly set: (change: {
		showChart?: boolean;
		list?: ListSettings | null;
	}) => void;
	readonly disabled: boolean;
	readonly getTerm: (key: string) => string;
}

/** Hands on whatever is typed; a count the server would refuse is marked here and holds back the save. */
const RowCount: React.FC<{
	readonly first: number;
	readonly onChange: (first: number) => void;
	readonly disabled: boolean;
}> = ({ first, onChange, disabled }) => {
	const [typed, setTyped] = useState(String(first));
	const isWrong = !isRowCount(first);
	return (
		<TextField
			type="number"
			size="small"
			// What was typed stays as typed, unless the count was changed from elsewhere.
			value={Number(typed) === first ? typed : String(first)}
			disabled={disabled}
			error={isWrong}
			helperText={isWrong ? `1 to ${MOST_ROWS}` : undefined}
			sx={{ width: 100 }}
			slotProps={{
				htmlInput: { min: 1, max: MOST_ROWS, "aria-label": "Number of rows" },
			}}
			onChange={(event) => {
				setTyped(event.target.value);
				onChange(Number(event.target.value));
			}}
		/>
	);
};

type ListDetailsProps = Pick<
	ListChoicesProps,
	"offered" | "disabled" | "getTerm"
> & {
	readonly list: ListSettings;
	readonly set: (list: ListSettings) => void;
};

const ListDetails: React.FC<
	ListDetailsProps &
		Pick<ReturnType<typeof useItemFields>, "fields" | "isPending" | "isFailed">
> = ({
	offered,
	fields,
	isPending,
	isFailed,
	list,
	set,
	disabled,
	getTerm,
}) => {
	const id = useId();
	const columns = listColumnsOf(
		[...offered, ...fields.map((field) => fieldColumnIdOf(field.id))],
		{ getTerm, fields },
	);
	const headerOf = (columnId: string) =>
		columns.find((column) => column.id === columnId)?.header;
	const known = list.columns.filter((columnId) => headerOf(columnId));
	const orderWords = orderChoicesOf(
		columns.find((column) => column.id === list.orderBy)?.compares,
	);

	const pick = (picked: string[]) => {
		const next = listWithColumns(list, picked, (columnId) =>
			Boolean(headerOf(columnId)),
		);
		if (next) set(next);
	};

	return (
		<Stack spacing={2} sx={{ alignItems: "flex-start" }}>
			<FormControl size="small" sx={{ minWidth: 260 }} disabled={disabled}>
				<InputLabel id={`${id}-columns`}>Columns</InputLabel>
				<Select<string[]>
					multiple
					labelId={`${id}-columns`}
					label="Columns"
					value={known}
					renderValue={(picked) => picked.map(headerOf).join(", ")}
					onChange={(event) => pick([...(event.target.value as string[])])}
				>
					{columns.map((column) => (
						<MenuItem key={column.id} value={column.id}>
							<Checkbox checked={known.includes(column.id)} />
							<ListItemText primary={column.header} />
						</MenuItem>
					))}
				</Select>
			</FormControl>
			{(isPending || isFailed) && (
				<Typography variant="body2" color="text.secondary">
					{isFailed
						? "Could not load the additional fields."
						: "Loading the additional fields..."}
				</Typography>
			)}
			<Stack direction="row" spacing={2} sx={{ alignItems: "center" }}>
				<FormControl size="small" sx={{ minWidth: 200 }} disabled={disabled}>
					<InputLabel id={`${id}-order`}>Order by</InputLabel>
					<Select
						labelId={`${id}-order`}
						label="Order by"
						value={headerOf(list.orderBy) ? list.orderBy : ""}
						onChange={(event) => set({ ...list, orderBy: event.target.value })}
					>
						{known.map((columnId) => (
							<MenuItem key={columnId} value={columnId}>
								{headerOf(columnId)}
							</MenuItem>
						))}
					</Select>
				</FormControl>
				<RadioGroup
					row
					value={list.descending ? "desc" : "asc"}
					onChange={(event) =>
						set({ ...list, descending: event.target.value === "desc" })
					}
				>
					{[
						["desc", orderWords.descending],
						["asc", orderWords.ascending],
					].map(([value, label]) => (
						<FormControlLabel
							key={value}
							value={value}
							label={label}
							control={<Radio />}
							disabled={disabled}
						/>
					))}
				</RadioGroup>
			</Stack>
			<Stack direction="row" spacing={2} sx={{ alignItems: "center" }}>
				<FormLabel id={`${id}-rows`}>Show</FormLabel>
				<RadioGroup
					row
					aria-labelledby={`${id}-rows`}
					value={(list.first ?? null) === null ? "all" : "first"}
					onChange={(event) =>
						set({
							...list,
							first: event.target.value === "first" ? ROWS_AT_FIRST : null,
						})
					}
				>
					{[
						["all", "All"],
						["first", "First"],
					].map(([value, label]) => (
						<FormControlLabel
							key={value}
							value={value}
							label={label}
							control={<Radio />}
							disabled={disabled}
						/>
					))}
				</RadioGroup>
				{(list.first ?? null) === null ? null : (
					<RowCount
						first={list.first as number}
						disabled={disabled}
						onChange={(first) => set({ ...list, first })}
					/>
				)}
			</Stack>
		</Stack>
	);
};

const ListDetailsOfUnit: React.FC<
	ListDetailsProps & { readonly unit: UnitKey }
> = ({ unit, ...details }) => (
	<ListDetails {...details} {...useItemFields(unit, NO_DAYS, true)} />
);

/** Additional fields belong to a unit, so without one the list offers the chart's own columns only. */
const ListDetailsWithFields: React.FC<
	ListDetailsProps & { readonly unit?: UnitKey }
> = ({ unit, ...details }) =>
	unit ? (
		<ListDetailsOfUnit unit={unit} {...details} />
	) : (
		<ListDetails fields={[]} isPending={false} isFailed={false} {...details} />
	);

/** Whether a section shows its chart, a list of the items behind it, or both, and what that list holds. */
const ListChoices: React.FC<ListChoicesProps> = ({
	chart,
	offered,
	unit,
	showChart,
	list,
	set,
	disabled,
	getTerm,
}) => (
	<>
		<Stack direction="row" spacing={2}>
			<FormControlLabel
				label="Show chart"
				control={
					<Checkbox
						checked={showChart || !list}
						// One of the two always stays on.
						disabled={disabled || !list}
						onChange={(_, checked) => set({ showChart: checked })}
					/>
				}
			/>
			<FormControlLabel
				label="Show list"
				control={
					<Checkbox
						checked={!!list}
						disabled={disabled || (!!list && !showChart)}
						onChange={(_, checked) =>
							set({ list: checked ? startListOf(chart, offered) : null })
						}
					/>
				}
			/>
		</Stack>
		{list && (
			<ListDetailsWithFields
				offered={offered}
				unit={unit}
				list={list}
				set={(changed) => set({ list: changed })}
				disabled={disabled}
				getTerm={getTerm}
			/>
		)}
	</>
);

export default ListChoices;
