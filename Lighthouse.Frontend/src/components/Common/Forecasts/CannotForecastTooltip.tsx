import { Tooltip } from "@mui/material";
import type React from "react";
import type { IOutlookReason } from "../../../models/OutlookReason";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import { cannotForecastReason } from "../../../utils/forecast/cannotForecast";
import { outlookReasonLines } from "../../../utils/forecast/outlookReasonLines";

interface CannotForecastTooltipProps {
	outlookReasons?: IOutlookReason[];
	teamsWithoutForecast?: string[];
	children: React.ReactElement;
}

/** Says why there is no date: every reason grouped when the backend sent them, else the Teams without a forecast. */
export const CannotForecastTooltip: React.FC<CannotForecastTooltipProps> = ({
	outlookReasons = [],
	teamsWithoutForecast = [],
	children,
}) => {
	const { getTerm } = useTerminology();

	const lines =
		outlookReasons.length > 0
			? outlookReasonLines(outlookReasons, {
					feature: getTerm(TERMINOLOGY_KEYS.FEATURE),
					features: getTerm(TERMINOLOGY_KEYS.FEATURES),
					workItems: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
					team: getTerm(TERMINOLOGY_KEYS.TEAM),
					teams: getTerm(TERMINOLOGY_KEYS.TEAMS),
				})
			: [cannotForecastReason(teamsWithoutForecast)];

	return <Tooltip title={lines.join(" ")}>{children}</Tooltip>;
};
