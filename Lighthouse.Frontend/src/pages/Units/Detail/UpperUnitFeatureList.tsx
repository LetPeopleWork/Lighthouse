import type { GridValidRowModel } from "@mui/x-data-grid";
import type React from "react";
import { useCallback, useMemo } from "react";
import type { DataGridColumn } from "../../../components/Common/DataGrid/types";
import {
	createForecastedStartColumn,
	createForecastsColumn,
	createNameColumn,
	createParentColumn,
	createStateColumn,
} from "../../../components/Common/FeatureListDataGrid/columns";
import FeatureListDataGrid from "../../../components/Common/FeatureListDataGrid/FeatureListDataGrid";
import FeatureProgressIndicator from "../../../components/Common/FeatureListDataGrid/FeatureProgressIndicator";
import { useFeatureChildItems } from "../../../components/Common/FeatureListDataGrid/useFeatureChildItems";
import WorkItemsDialog from "../../../components/Common/WorkItemsDialog/WorkItemsDialog";
import { useFeatureList } from "../../../hooks/useFeatureList";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import { useLevels } from "../../../hooks/useLevels";
import type { IFeature } from "../../../models/Feature";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import {
	TerminologyOverride,
	useTerminology,
} from "../../../services/TerminologyContext";
import { getWorkItemName } from "../../../utils/featureName";
import { fireAndForget } from "../../../utils/fireAndForget";
import ItemsHeldElsewhereNote from "./ItemsHeldElsewhereNote";
import ItemsWithoutParentNote from "./ItemsWithoutParentNote";
import { noteWordsOf } from "./levelNoteWords";

const NO_FEATURES: IFeature[] = [];

interface UpperUnitFeatureListProps {
	upperUnit: IUpperUnit;
	/** The level the unit sits on: its list is asked for at that level and the notes use that level's words. */
	unitLevel: number;
}

const UpperUnitFeatureList: React.FC<UpperUnitFeatureListProps> = ({
	upperUnit,
	unitLevel,
}) => {
	const featureList = useFeatureList({
		kind: "upper",
		level: unitLevel,
		id: upperUnit.id,
	});
	const features = featureList.data?.features ?? NO_FEATURES;
	const { parentsByReferenceId } = featureList;

	const { getTerm } = useTerminology();
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
	const itemWords = useLevelItemWords()(unitLevel);
	const featureTerm = itemWords.itemSingular;
	const featuresTerm = itemWords.itemPlural;
	const childItemsTerm = itemWords.sizedBy?.plural ?? workItemsTerm;
	const itemTerms = useMemo(
		() => ({
			[TERMINOLOGY_KEYS.FEATURE]: featureTerm,
			[TERMINOLOGY_KEYS.FEATURES]: featuresTerm,
		}),
		[featureTerm, featuresTerm],
	);
	const upperUnitTerm = getTerm(TERMINOLOGY_KEYS.PORTFOLIO);
	const levels = useLevels();
	const noteWords = noteWordsOf(levels.answer, unitLevel, {
		items: featuresTerm,
		unit: upperUnitTerm,
	});

	const {
		selectedFeature,
		items: featureWorkItems,
		hiddenCount: hiddenWorkItemsCount,
		status: featureWorkItemsStatus,
		show: handleShowFeatureDetails,
		close: handleCloseWorkItemsDialog,
	} = useFeatureChildItems();

	const columns: DataGridColumn<IFeature & GridValidRowModel>[] = useMemo(
		() => [
			createNameColumn(featureTerm),
			{
				field: "progress",
				headerName: "Progress",
				width: 400,
				sortable: false,
				renderCell: ({ row }) => (
					<FeatureProgressIndicator
						feature={row}
						leafUnits={upperUnit.involvedTeams}
						isUsingDefaultFeatureSize={row.isUsingDefaultFeatureSize}
						onShowDetails={() => Promise.resolve(handleShowFeatureDetails(row))}
					/>
				),
			},
			createParentColumn(parentsByReferenceId),
			createForecastedStartColumn(),
			createForecastsColumn(),
			createStateColumn(),
		],
		[
			featureTerm,
			upperUnit.involvedTeams,
			parentsByReferenceId,
			handleShowFeatureDetails,
		],
	);

	const getActiveWorkTeams = useCallback(
		(row: IFeature) => {
			const leafUnitIdsAtWork = new Set(
				(featureList.data?.activeWork ?? [])
					.filter((work) => work.featureReferenceIds.includes(row.referenceId))
					.map((work) => work.teamId),
			);
			return upperUnit.involvedTeams.filter((team) =>
				leafUnitIdsAtWork.has(team.id),
			);
		},
		[upperUnit.involvedTeams, featureList.data],
	);

	const isActiveThroughUnreadableTeams = useCallback(
		(row: IFeature) =>
			(featureList.data?.activeThroughUnreadableTeams ?? []).includes(
				row.referenceId,
			),
		[featureList.data],
	);

	return (
		<TerminologyOverride terms={itemTerms}>
			<ItemsHeldElsewhereNote
				words={noteWords}
				items={featureList.data?.heldElsewhere}
				look={featureList.look}
				onRetry={() => fireAndForget(featureList.refetch())}
			/>
			<ItemsWithoutParentNote
				words={noteWords}
				count={featureList.data?.withoutParent}
				look={featureList.look}
				onRetry={() => fireAndForget(featureList.refetch())}
			/>
			<FeatureListDataGrid
				features={features}
				columns={columns}
				storageKey={`portfolio-features-${upperUnit.id}`}
				hideCompletedStorageKey={`lighthouse_hide_completed_features_portfolio_${upperUnit.id}`}
				status={featureList.look}
				// Until an answer has arrived the list is not empty, only unanswered, so it must not claim to be.
				emptyStateMessage={
					featureList.look === "ready"
						? `This ${upperUnitTerm} has no ${featuresTerm} yet.`
						: ""
				}
				allCompletedMessage={(count) =>
					`All ${count} ${featuresTerm} are completed. Turn off Hide Completed ${featuresTerm} to see them.`
				}
				failureMessage={`The ${featuresTerm} couldn't be loaded.`}
				onRetry={() => fireAndForget(featureList.refetch())}
				getActiveWorkTeams={getActiveWorkTeams}
				isActiveThroughUnreadableTeams={isActiveThroughUnreadableTeams}
				showPosition
				// A move renumbers the whole instance, so the places every row shows are re-read, not patched.
				onOrderChanged={async () => {
					await featureList.refetch();
				}}
			/>
			{selectedFeature && (
				<WorkItemsDialog
					title={`${getWorkItemName(selectedFeature.name, selectedFeature.referenceId)} ${childItemsTerm}`}
					items={featureWorkItems}
					hiddenCount={hiddenWorkItemsCount}
					open
					context="featureChildren"
					ownerKind="portfolio"
					status={featureWorkItemsStatus}
					onClose={handleCloseWorkItemsDialog}
				/>
			)}
		</TerminologyOverride>
	);
};

export default UpperUnitFeatureList;
