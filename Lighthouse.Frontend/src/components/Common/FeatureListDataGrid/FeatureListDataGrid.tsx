import {
	Box,
	FormControlLabel,
	Paper,
	Switch,
	TableContainer,
} from "@mui/material";
import type { GridValidRowModel } from "@mui/x-data-grid";
import type React from "react";
import { useContext, useMemo, useRef, useState } from "react";
import { useFeatureOrdering } from "../../../hooks/useFeatureOrdering";
import { useHideCompletedFeatures } from "../../../hooks/useHideCompletedFeatures";
import { termsWithoutALevel } from "../../../hooks/useItemWarningTerms";
import type { IFeature } from "../../../models/Feature";
import type { FeatureMoveTarget } from "../../../models/FeatureOrdering";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { WidgetBody } from "../../../pages/Common/MetricsView/WidgetShell";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import DataGridBase from "../DataGrid/DataGridBase";
import {
	createActiveWorkColumn,
	createDependsOnColumn,
	createFeatureOrderingActionsColumn,
	createPositionColumn,
	createWarningsColumn,
} from "./columns";
import type { FeatureListDataGridProps } from "./types";

export const noFeatureMatchMessage = (
	featuresTerm: string,
	text: string,
): string => `No ${featuresTerm} match "${text}".`;

const FeatureListDataGrid: React.FC<FeatureListDataGridProps> = ({
	features,
	columns,
	storageKey,
	hideCompletedStorageKey,
	loading = false,
	status,
	emptyStateMessage,
	allCompletedMessage,
	failureMessage,
	onRetry,
	getActiveWorkTeams,
	isActiveThroughUnreadableTeams,
	showPosition = false,
	onOrderChanged,
	enableExport = false,
	exportFileName,
	exportTable,
	itemsTerm,
	warningTerms,
}) => {
	const { getTerm } = useTerminology();
	const terms = warningTerms ?? termsWithoutALevel(getTerm);
	const featuresTerm = itemsTerm ?? getTerm(TERMINOLOGY_KEYS.FEATURES);

	// The column names whoever owns the order, and the same hook decides whether a row may be moved. The
	// factories stay policy-ignorant - they take what they are given - so this is the one place the two
	// headings and the one verdict are chosen.
	const { positionColumnLabel, resolveMoveGate } = useFeatureOrdering();
	const { featureService } = useContext(ApiServiceContext);

	// "Up" has no predictable meaning in a list a column is sorting, so the grid has to know.
	const [isSortActive, setIsSortActive] = useState(false);

	// A visit reports its first search once. The latch is spent only when the use was recorded, so an
	// answer that has not arrived yet does not use up the one report.
	const reportUsage = useUsageDataReporter();
	const searchReported = useRef(false);
	const reportSearchOnce = (text: string) => {
		if (searchReported.current || text.trim() === "") return;
		searchReported.current = reportUsage({
			name: UsageDataEventName.FeatureListSearched,
		});
	};

	const { hideCompleted, handleToggleChange } = useHideCompletedFeatures(
		hideCompletedStorageKey,
	);

	const filteredFeatures = useMemo(() => {
		return hideCompleted
			? features.filter(
					(feature) =>
						feature.stateCategory !== "Done" ||
						feature.getRemainingWorkForFeature() > 0,
				)
			: features;
	}, [features, hideCompleted]);

	// A scan per rendered row would be quadratic, and this list has to stay usable at five hundred rows.
	const rowIndexById = useMemo(
		() => new Map(filteredFeatures.map((row, index) => [row.id, index])),
		[filteredFeatures],
	);

	// The rows either side of a Feature AS SHOWN. Hidden Done Features and anything the grid filtered out
	// are jumped over rather than landed on, which is why this reads the rendered list and not the raw one.
	const neighboursFor = (feature: IFeature) => {
		const index = rowIndexById.get(feature.id) ?? -1;

		return {
			firstId: filteredFeatures[0]?.id,
			previousId: index > 0 ? filteredFeatures[index - 1].id : undefined,
			nextId: index < 0 ? undefined : filteredFeatures[index + 1]?.id,
		};
	};

	const moveFeature = async (featureId: number, target: FeatureMoveTarget) => {
		await featureService.moveFeature(featureId, target);
		await onOrderChanged?.();
	};

	// The caller supplies the name column first and the surface-specific ones last; the shared columns
	// every feature list carries are inserted around them here.
	const [nameColumn, ...surfaceColumns] = columns;
	const activeWorkColumn = getActiveWorkTeams
		? createActiveWorkColumn(getActiveWorkTeams, isActiveThroughUnreadableTeams)
		: null;
	const gridColumns = [
		...(showPosition ? [createPositionColumn(positionColumnLabel)] : []),
		nameColumn,
		createWarningsColumn(terms),
		...(activeWorkColumn ? [activeWorkColumn] : []),
		...surfaceColumns,
		createDependsOnColumn(terms),
		// The two surfaces that show a place are the two that let you change it, so one flag names both
		// and neither caller passes the menu in.
		...(showPosition
			? [
					createFeatureOrderingActionsColumn({
						resolveGate: (feature) =>
							resolveMoveGate(feature, { isSortActive }),
						neighboursFor,
						onMove: moveFeature,
					}),
				]
			: []),
	];

	const everyFeatureIsHidden =
		features.length > 0 && filteredFeatures.length === 0;
	const noRowsMessage =
		everyFeatureIsHidden && allCompletedMessage
			? allCompletedMessage(features.length)
			: emptyStateMessage;

	const grid = (
		<DataGridBase
			rows={filteredFeatures as (IFeature & GridValidRowModel)[]}
			columns={gridColumns}
			storageKey={storageKey}
			loading={loading}
			emptyStateMessage={noRowsMessage}
			enableExport={enableExport}
			exportFileName={exportFileName}
			exportTable={exportTable}
			onSortModelChange={(model) => setIsSortActive(model.length > 0)}
			search={{
				placeholder: `Search ${featuresTerm}`,
				noMatchMessage: (text) => noFeatureMatchMessage(featuresTerm, text),
				onTextChange: reportSearchOnce,
			}}
		/>
	);

	return (
		<TableContainer component={Paper} data-widget-status={status}>
			<Box sx={{ display: "flex", justifyContent: "flex-end", p: 2, gap: 2 }}>
				<FormControlLabel
					control={
						<Switch
							checked={hideCompleted}
							onChange={handleToggleChange}
							color="primary"
							data-testid="hide-completed-features-toggle"
						/>
					}
					label={`Hide Completed ${featuresTerm}`}
				/>
			</Box>
			{status ? (
				<WidgetBody
					widgetKey="feature-list"
					status={status}
					hasContentToDim={features.length > 0}
					failureMessage={failureMessage}
					onRetry={onRetry}
				>
					{grid}
				</WidgetBody>
			) : (
				grid
			)}
		</TableContainer>
	);
};

export default FeatureListDataGrid;
