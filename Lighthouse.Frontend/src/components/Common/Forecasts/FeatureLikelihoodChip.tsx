import { Chip } from "@mui/material";
import type React from "react";
import type { IFeatureLikelihood } from "../../../models/Delivery";
import { teamReasonsOf } from "../../../utils/forecast/cannotForecast";
import { featureLikelihoodLabel } from "../../../utils/forecast/featureLikelihoodLabel";
import { CannotForecastTooltip } from "./CannotForecastTooltip";
import { ForecastLevel } from "./ForecastLevel";

export interface FeatureLikelihoodChipProps {
	featureLikelihood: IFeatureLikelihood;
	hasRemainingWork: boolean;
}

export const FeatureLikelihoodChip: React.FC<FeatureLikelihoodChipProps> = ({
	featureLikelihood,
	hasRemainingWork,
}) => {
	const teamReasons = teamReasonsOf(featureLikelihood);

	const chip = (
		<Chip
			label={featureLikelihoodLabel(featureLikelihood, hasRemainingWork)}
			size="small"
			sx={{
				bgcolor: new ForecastLevel(featureLikelihood.likelihoodPercentage)
					.color,
				color: "#fff",
				fontWeight: "bold",
			}}
		/>
	);

	if (teamReasons.length === 0) {
		return chip;
	}

	return (
		<CannotForecastTooltip outlookReasons={teamReasons}>
			<span>{chip}</span>
		</CannotForecastTooltip>
	);
};
