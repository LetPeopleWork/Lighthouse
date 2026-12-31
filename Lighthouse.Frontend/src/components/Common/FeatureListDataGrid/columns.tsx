import { Box, Link, Tooltip, Typography } from "@mui/material";
import {
	type GridSortCellParams,
	type GridValidRowModel,
	gridStringOrNumberComparator,
} from "@mui/x-data-grid";
import type { ParentWorkItem } from "../../../hooks/useParentWorkItems";
import type { IEntityReference } from "../../../models/EntityReference";
import type { IFeature } from "../../../models/Feature";
import {
	type IFeatureDependency,
	isSetAside,
	isWorthWarningAbout,
} from "../../../models/FeatureDependency";
import {
	type DependencyTerms,
	reasonSentence,
	withheldName,
} from "../../../utils/dependencies/dependencySentences";
import { getWorkItemName } from "../../../utils/featureName";
import type { FeatureWarningTerms } from "../../../utils/features/featureWarningSentences";
import {
	CANNOT_FORECAST_SHORT,
	cannotBeForecast,
} from "../../../utils/forecast/cannotForecast";
import type { DataGridColumn } from "../DataGrid/types";
import FeatureName from "../FeatureName/FeatureName";
import { CannotForecastTooltip } from "../Forecasts/CannotForecastTooltip";
import ForecastInfoList from "../Forecasts/ForecastInfoList";
import ParentWorkItemCell, {
	parentWorkItemText,
} from "../ParentWorkItemCell/ParentWorkItemCell";
import ActiveWorkIndicator from "./ActiveWorkIndicator";
import FeatureMoveMenu from "./FeatureMoveMenu";
import ForecastedStartCell from "./ForecastedStartCell";
import type { FeatureOrderingBinding, TermsOfRow } from "./types";
import WarningsIndicator from "./WarningsIndicator";

type NamedWorkItemRow = GridValidRowModel &
	Pick<IFeature, "name" | "referenceId"> & { url?: string | null };

// Every list of Features or Work Items names its rows through this column, so a name reads the same
// wherever it appears.
export const createNameColumn = <
	T extends NamedWorkItemRow = IFeature & GridValidRowModel,
>(
	itemTerm: string,
): DataGridColumn<T> => ({
	field: "name",
	headerName: `${itemTerm} Name`,
	hideable: false,
	width: 300,
	flex: 1,
	valueGetter: (_value, row) => getWorkItemName(row.name, row.referenceId),
	// The value carries the reference ID, so sorting by it would order by ID; keep ordering by name.
	// DataGridColumn types the cell params as unknown and the grid API hands rows back untyped, so both
	// are narrowed here once, to the column's own row type.
	sortComparator: (_first, _second, firstParams, secondParams) => {
		const first = firstParams as GridSortCellParams;
		const second = secondParams as GridSortCellParams;
		const rowOf = (params: GridSortCellParams) =>
			params.api.getRow(params.id) as T | null;
		return gridStringOrNumberComparator(
			rowOf(first)?.name,
			rowOf(second)?.name,
			first,
			second,
		);
	},
	renderCell: ({ row }) => (
		<FeatureName
			name={getWorkItemName(row.name, row.referenceId)}
			url={row.url ?? ""}
		/>
	),
});

/** The names of the Portfolios a Feature belongs to, joined by ", ": the text a search matches. */
export const projectNamesText = (feature: Pick<IFeature, "projects">): string =>
	feature.projects.map((project) => project.name).join(", ");

// Named for what it answers rather than for what it is. "Forecasts" said nothing about which end of a
// Feature it meant, which only became a question once a second forecast column sat next to it.
export const createForecastsColumn = (
	headerName = "Forecasted Completion",
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "forecasts",
	headerName,
	width: 200,
	sortable: false,
	renderCell: ({ row }) => (
		<Box data-testid="feature-forecast-cell">
			{cannotBeForecast({
				teamsWithoutForecast: row.teamsWithoutForecast,
				outlookReasons: row.outlookReasons,
			}) ? (
				<CannotForecastTooltip
					outlookReasons={row.outlookReasons}
					teamsWithoutForecast={row.teamsWithoutForecast}
				>
					<Typography variant="body2" color="text.secondary">
						{CANNOT_FORECAST_SHORT}
					</Typography>
				</CannotForecastTooltip>
			) : (
				<ForecastInfoList title={""} forecasts={row.forecasts} />
			)}
		</Box>
	),
});

// Beside the completion column and following it: same width, same percentile presentation, same empty
// state. A start and a completion answer the same kind of question, and a column that rendered one of
// them differently would read as a different kind of answer.
export const createForecastedStartColumn = (
	headerName = "Forecasted Start",
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "startForecast",
	headerName,
	width: 200,
	sortable: false,
	renderCell: ({ row }) => (
		<Box data-testid="feature-forecasted-start-cell">
			<ForecastedStartCell feature={row} />
		</Box>
	),
});

// The value is the backend-supplied global position, never the row index - the grid may be filtered.
export const createPositionColumn = (
	headerLabel: string,
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "position",
	headerName: headerLabel,
	width: 70,
	sortable: true,
	valueGetter: (_, row) => row.position,
	renderCell: ({ row }) => <span>{row.position ?? ""}</span>,
});

// The four gestures live behind one menu so a row gains one control, not four.
export const createFeatureOrderingActionsColumn = (
	binding: FeatureOrderingBinding,
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "featureOrderingActions",
	headerName: "",
	width: 60,
	fit: { kind: "actions" },
	sortable: false,
	filterable: false,
	renderCell: ({ row }) => (
		<FeatureMoveMenu
			feature={row}
			gate={binding.resolveGate(row)}
			onMove={(target) => binding.onMove(row.id, target)}
			visibleNeighbours={binding.neighboursFor(row)}
		/>
	),
});

export const createStateColumn = (): DataGridColumn<
	IFeature & GridValidRowModel
> => ({
	field: "state",
	headerName: "State",
	width: 150,
	sortable: true,
	renderCell: ({ row }) => <span>{row.state}</span>,
});

const termsFor = <TTerms extends object>(
	terms: TermsOfRow<TTerms>,
	row: IFeature,
): TTerms => (typeof terms === "function" ? terms(row) : terms);

export const createWarningsColumn = (
	terms: TermsOfRow<FeatureWarningTerms>,
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "warnings",
	headerName: "Warnings",
	type: "boolean",
	width: 90,
	sortable: true,
	// The sort has to see everything the icon shows, or a row whose only warning is about a dependency
	// sorts as though it were clean and the column quietly stops being a way to find them.
	valueGetter: (_, row) =>
		(row.stateCategory === "Done" && row.getRemainingWorkForFeature() > 0) ||
		row.isUsingDefaultFeatureSize ||
		row.hasNoChildWorkItemsYet === true ||
		(row.dependsOn ?? []).some(isWorthWarningAbout),
	renderCell: ({ row }) => (
		<WarningsIndicator
			isDoneWithRemainingWork={
				row.stateCategory === "Done" && row.getRemainingWorkForFeature() > 0
			}
			isUsingDefaultFeatureSize={row.isUsingDefaultFeatureSize}
			hasNoChildWorkItemsYet={row.hasNoChildWorkItemsYet}
			dependencies={row.dependsOn}
			terms={termsFor(terms, row)}
		/>
	),
});

export const createActiveWorkColumn = (
	getTeams: (row: IFeature) => IEntityReference[],
	isActiveThroughUnreadableTeams: (row: IFeature) => boolean = () => false,
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "activeWork",
	headerName: "Active Work",
	type: "boolean",
	width: 110,
	sortable: true,
	valueGetter: (_, row) =>
		getTeams(row).length > 0 || isActiveThroughUnreadableTeams(row),
	renderCell: ({ row }) => (
		<ActiveWorkIndicator
			teams={getTeams(row)}
			activeThroughUnreadableTeams={isActiveThroughUnreadableTeams(row)}
		/>
	),
});

// Most Features wait on nothing, so the cell stays blank in that case, the same way a missing position
// is left blank. Each one it does wait on gets its own line: a reader scanning the column is looking
// for which Features are involved, and a run-on line makes them read it twice.
const renderDependsOn = (row: IFeature, terms: DependencyTerms) => (
	<Box sx={{ py: 0.5 }}>
		{(row.dependsOn ?? []).map((dependency, index) => (
			<Typography
				// A withheld entry carries no id of its own to be listed under - that is what withholding it
				// means - so it is the one case keyed by where it sits.
				key={
					dependency.isWithheld ? `withheld-${index}` : dependency.referenceId
				}
				variant="body2"
				component="div"
				data-testid={`depends-on-${row.referenceId}`}
				sx={isSetAside(dependency) ? { color: "text.disabled" } : undefined}
			>
				{renderSetAsideOrNot(dependency, terms)}
			</Typography>
		))}
	</Box>
);

// Nothing warns about a dependency somebody chose to set aside, so this entry is the only place a reader
// is told it has been - which is why the name is dimmed as well as explained: a tooltip nobody knows to
// hover over says nothing at all.
const renderSetAsideOrNot = (
	dependency: IFeatureDependency,
	terms: DependencyTerms,
) => {
	if (!isSetAside(dependency)) {
		return renderDependency(dependency);
	}

	const waitedOn = dependency.isWithheld
		? withheldName(terms)
		: dependency.name;

	return (
		<Tooltip title={reasonSentence("IgnoredByPortfolio", waitedOn, terms)}>
			<span data-testid="dependency-set-aside">
				{renderDependency(dependency)}
			</span>
		</Tooltip>
	);
};

const renderDependency = (dependency: IFeatureDependency) => {
	if (dependency.isWithheld) {
		return <em>No access</em>;
	}

	const named = `${dependency.referenceId}: ${dependency.name}`;

	if (!dependency.url) {
		return <span>{named}</span>;
	}

	return (
		<Link href={dependency.url} target="_blank" rel="noopener noreferrer">
			{named}
		</Link>
	);
};

// The text a cut Dependencies cell offers in its tooltip: every dependency, named as the cell names it.
const dependenciesText = (dependencies: IFeatureDependency[]): string =>
	dependencies
		.map((dependency) =>
			dependency.isWithheld
				? "No access"
				: `${dependency.referenceId}: ${dependency.name}`,
		)
		.join(", ");

export const createDependsOnColumn = (
	terms: TermsOfRow<DependencyTerms>,
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "dependsOn",
	headerName: "Dependencies",
	width: 260,
	fit: { kind: "text" },
	sortable: true,
	// Sorted by how many a Feature waits on: the list itself has no order a reader would sort by, and
	// the question the column answers first is which rows are entangled at all.
	valueGetter: (_, row) => (row.dependsOn ?? []).length,
	valueFormatter: (_, row) => dependenciesText(row.dependsOn ?? []),
	renderCell: ({ row }) => renderDependsOn(row, termsFor(terms, row)),
});

export const createParentColumn = (
	parentMap: Map<string, ParentWorkItem>,
): DataGridColumn<IFeature & GridValidRowModel> => ({
	field: "parent",
	headerName: "Parent",
	width: 300,
	fit: { kind: "text" },
	sortable: false,
	valueGetter: (_, row) =>
		parentWorkItemText(row.parentWorkItemReference, parentMap),
	renderCell: ({ row }) => (
		<Box>
			<ParentWorkItemCell
				parentReference={row.parentWorkItemReference}
				parentMap={parentMap}
				item={row}
			/>
		</Box>
	),
});
