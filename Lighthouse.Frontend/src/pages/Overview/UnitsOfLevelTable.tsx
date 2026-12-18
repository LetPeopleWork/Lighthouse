import AddIcon from "@mui/icons-material/Add";
import type React from "react";
import { useNavigate } from "react-router";
import { LicenseTooltip } from "../../components/App/License/LicenseToolTip";
import ActionButton from "../../components/Common/ActionButton/ActionButton";
import DataOverviewTable from "../../components/Common/DataOverviewTable/DataOverviewTable";
import { useLevelItemWords } from "../../hooks/useLevelItemWords";
import { useLicenseRestrictions } from "../../hooks/useLicenseRestrictions";
import {
	listCouldNotBeLoaded,
	listOf,
	useUnitsOfLevelQuery,
} from "../../hooks/useUnitLists";
import type { IFeatureOwner } from "../../models/IFeatureOwner";
import { freeLimitSentence } from "../../models/Levels/freeLimitSentence";
import type { UpperLevelOfList } from "../../models/Mapping/UnitLevel";
import { newUnitAddress } from "../../models/Units/unitAddress";
import { reportFailedNavigation } from "../../utils/navigation";

interface UnitsOfLevelTableProps {
	upperLevel: UpperLevelOfList;
	unitSingular: string;
	unitPlural: string;
	filterText: string;
	canAdd: boolean;
	canEditRow: (row: IFeatureOwner) => boolean;
	canDeleteRow: (row: IFeatureOwner) => boolean;
	canCloneRow: (row: IFeatureOwner) => boolean;
	onDelete: (row: IFeatureOwner, level: UpperLevelOfList) => void;
}

/**
 * The table of one level above the Teams, the same for every such level: its units, named in the level's own
 * words, with its own Add button, a spinner while they are on their way and a message when they could not be loaded.
 */
const UnitsOfLevelTable: React.FC<UnitsOfLevelTableProps> = ({
	upperLevel,
	unitSingular,
	unitPlural,
	filterText,
	canAdd,
	canEditRow,
	canDeleteRow,
	canCloneRow,
	onDelete,
}) => {
	const navigate = useNavigate();
	const unitsRead = useUnitsOfLevelQuery(upperLevel);
	const units = listOf(unitsRead);
	const itemWords = useLevelItemWords()(upperLevel);
	const hasError = listCouldNotBeLoaded(unitsRead);
	const {
		status: licenseCheckStatus,
		canCreatePortfolio,
		maxPortfoliosWithoutPremium,
	} = useLicenseRestrictions();

	const addUnit = () => {
		reportFailedNavigation(navigate(newUnitAddress(upperLevel)));
		return Promise.resolve();
	};

	return (
		<DataOverviewTable
			data={units ?? []}
			title={unitPlural}
			itemSingular={itemWords.itemSingular}
			itemPlural={itemWords.itemPlural}
			api="portfolios"
			level={upperLevel}
			isLoading={units === undefined && !hasError}
			hasError={hasError}
			addButton={
				canAdd && (
					<LicenseTooltip
						canUseFeature={canCreatePortfolio}
						checkStatus={licenseCheckStatus}
						defaultTooltip=""
						premiumExtraInfo={freeLimitSentence(maxPortfoliosWithoutPremium, {
							unitSingular,
							unitPlural,
						})}
					>
						<span>
							<ActionButton
								buttonText={`Add ${unitSingular}`}
								startIcon={<AddIcon />}
								onClickHandler={addUnit}
								buttonVariant="contained"
								disabled={!canCreatePortfolio}
							/>
						</span>
					</LicenseTooltip>
				)
			}
			onDelete={(row) => onDelete(row, upperLevel)}
			filterText={filterText}
			canEditRow={canEditRow}
			canDeleteRow={canDeleteRow}
			canCloneRow={canCloneRow}
		/>
	);
};

export default UnitsOfLevelTable;
