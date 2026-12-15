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
import type { IFeature } from "../../../models/Feature";
import type { IPortfolio } from "../../../models/Portfolio/Portfolio";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import { getWorkItemName } from "../../../utils/featureName";
import { fireAndForget } from "../../../utils/fireAndForget";
import ItemsWithoutParentNote from "../../Units/Detail/ItemsWithoutParentNote";
import ItemsHeldElsewhereNote from "./ItemsHeldElsewhereNote";

const NO_FEATURES: IFeature[] = [];

interface UpperUnitFeatureListProps {
	upperUnit: IPortfolio;
}

const UpperUnitFeatureList: React.FC<UpperUnitFeatureListProps> = ({
	upperUnit,
}) => {
	const featureList = useFeatureList({ kind: "portfolio", id: upperUnit.id });
	const features = featureList.data?.features ?? NO_FEATURES;
	const { parentsByReferenceId } = featureList;

	const { getTerm } = useTerminology();
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
	const featureTerm = getTerm(TERMINOLOGY_KEYS.FEATURE);
	const featuresTerm = getTerm(TERMINOLOGY_KEYS.FEATURES);
	const upperUnitTerm = getTerm(TERMINOLOGY_KEYS.PORTFOLIO);

	const {
		selectedFeature,
		items: featureWorkItems,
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
						teams={upperUnit.involvedTeams}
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

	return (
		<>
			<ItemsHeldElsewhereNote
				items={featureList.data?.heldElsewhere}
				look={featureList.look}
				onRetry={() => fireAndForget(featureList.refetch())}
			/>
			<ItemsWithoutParentNote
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
				showPosition
				// A move renumbers the whole instance, so the places every row shows are re-read, not patched.
				onOrderChanged={async () => {
					await featureList.refetch();
				}}
			/>
			{selectedFeature && (
				<WorkItemsDialog
					title={`${getWorkItemName(selectedFeature.name, selectedFeature.referenceId)} ${workItemsTerm}`}
					items={featureWorkItems}
					open
					context="featureChildren"
					ownerKind="portfolio"
					status={featureWorkItemsStatus}
					onClose={handleCloseWorkItemsDialog}
				/>
			)}
		</>
	);
};

export default UpperUnitFeatureList;
