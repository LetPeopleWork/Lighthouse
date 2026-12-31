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
import { useItemWarningTerms } from "../../../hooks/useItemWarningTerms";
import { useWords } from "../../../hooks/useWords";
import type { IFeature } from "../../../models/Feature";
import {
	UNNAMED_ITEM_WORDS,
	UNNAMED_UNIT_WORDS,
} from "../../../models/Levels/wordsOfLevel";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { TerminologyOverride } from "../../../services/TerminologyContext";
import { capitalised } from "../../../utils/capitalised";
import { getWorkItemName } from "../../../utils/featureName";
import { fireAndForget } from "../../../utils/fireAndForget";
import ItemsHeldElsewhereNote from "./ItemsHeldElsewhereNote";
import ItemsWithoutParentNote from "./ItemsWithoutParentNote";

const NO_FEATURES: IFeature[] = [];

const emptyListSentence = (
	unitWord: string | undefined,
	items: string,
): string =>
	unitWord
		? `This ${unitWord} has no ${items} yet.`
		: `There are no ${items} yet.`;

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

	const { unit, item } = useWords();
	const {
		itemSingular: featureTerm,
		itemPlural: featuresTerm,
		childItemPlural: childItemsTerm,
	} = item(unitLevel) ?? UNNAMED_ITEM_WORDS;
	const unitWord = unit(unitLevel)?.unitSingular;
	const warningTerms = useItemWarningTerms(unitLevel);
	const itemTerms = useMemo(
		() => ({
			[TERMINOLOGY_KEYS.FEATURE]: featureTerm,
			[TERMINOLOGY_KEYS.FEATURES]: featuresTerm,
		}),
		[featureTerm, featuresTerm],
	);
	const noteWords = {
		item: featureTerm,
		items: featuresTerm,
		unit: unitWord ?? UNNAMED_UNIT_WORDS.unitSingular,
	};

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
			createNameColumn(capitalised(featureTerm)),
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
				warningTerms={warningTerms}
				status={featureList.look}
				// Until an answer has arrived the list is not empty, only unanswered, so it must not claim to be.
				emptyStateMessage={
					featureList.look === "ready"
						? emptyListSentence(unitWord, featuresTerm)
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
