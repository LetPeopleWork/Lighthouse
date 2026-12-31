import CheckIcon from "@mui/icons-material/Check";
import { IconButton, Tooltip } from "@mui/material";
import type React from "react";
import type { IFeatureDependency } from "../../../models/FeatureDependency";
import {
	type FeatureWarningTerms,
	featureWarningSentences,
} from "../../../utils/features/featureWarningSentences";
import WarningsIcon from "../WarningsIcon/WarningsIcon";

type WarningsIndicatorProps = {
	isDoneWithRemainingWork: boolean;
	isUsingDefaultFeatureSize: boolean;
	hasNoChildWorkItemsYet?: boolean;
	dependencies?: IFeatureDependency[];
	/** The words of the level the item belongs to. */
	terms: FeatureWarningTerms;
};

const WarningsIndicator: React.FC<WarningsIndicatorProps> = ({
	isDoneWithRemainingWork,
	isUsingDefaultFeatureSize,
	hasNoChildWorkItemsYet = false,
	dependencies = [],
	terms,
}) => {
	const warnings = featureWarningSentences(
		{
			isDoneWithRemainingWork,
			isUsingDefaultFeatureSize,
			hasNoChildWorkItemsYet,
			dependencies,
		},
		terms,
	);

	if (warnings.length === 0) {
		return (
			<Tooltip title="No warnings">
				<IconButton
					size="small"
					sx={{ ml: 1 }}
					aria-label="No warnings"
					data-testid="no-warnings"
				>
					<CheckIcon sx={{ color: "success.main" }} />
				</IconButton>
			</Tooltip>
		);
	}

	return <WarningsIcon warnings={warnings} />;
};

export default WarningsIndicator;
