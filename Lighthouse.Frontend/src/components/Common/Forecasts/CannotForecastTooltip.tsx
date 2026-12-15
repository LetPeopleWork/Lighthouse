import { Tooltip } from "@mui/material";
import type React from "react";
import { useLevels } from "../../../hooks/useLevels";
import { inOrdinalOrder } from "../../../models/Levels/Level";
import type { IOutlookReason } from "../../../models/OutlookReason";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import { cannotForecastReason } from "../../../utils/forecast/cannotForecast";
import {
	type LevelItemWords,
	outlookReasonLines,
} from "../../../utils/forecast/outlookReasonLines";

const noLevelWords = (): LevelItemWords | undefined => undefined;

const useReasonLines = (
	outlookReasons: IOutlookReason[],
	levelWords: (level: number) => LevelItemWords | undefined,
): string[] => {
	const { getTerm } = useTerminology();

	return outlookReasonLines(
		outlookReasons,
		{
			feature: getTerm(TERMINOLOGY_KEYS.FEATURE),
			features: getTerm(TERMINOLOGY_KEYS.FEATURES),
			workItems: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
			team: getTerm(TERMINOLOGY_KEYS.TEAM),
			teams: getTerm(TERMINOLOGY_KEYS.TEAMS),
		},
		levelWords,
	);
};

interface ReasonsTooltipProps {
	outlookReasons: IOutlookReason[];
	children: React.ReactElement;
}

/** Names the items of a reason in the words of their own level, which the levels read supplies. */
const TooltipInLevelWords: React.FC<ReasonsTooltipProps> = ({
	outlookReasons,
	children,
}) => {
	const levels = useLevels();
	const ordered = inOrdinalOrder(levels.answer ?? []);
	const levelWords = (level: number): LevelItemWords | undefined => {
		const at = ordered.findIndex((each) => each.level === level);
		return at < 0
			? undefined
			: { ...ordered[at], below: at > 0 ? ordered[at - 1] : undefined };
	};

	return (
		<Tooltip title={useReasonLines(outlookReasons, levelWords).join(" ")}>
			{children}
		</Tooltip>
	);
};

/** Names the items of a reason with the Feature and Work Item words, for a reason that carries no level. */
const TooltipInTermWords: React.FC<ReasonsTooltipProps> = ({
	outlookReasons,
	children,
}) => (
	<Tooltip title={useReasonLines(outlookReasons, noLevelWords).join(" ")}>
		{children}
	</Tooltip>
);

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
	if (outlookReasons.length === 0) {
		return (
			<Tooltip title={cannotForecastReason(teamsWithoutForecast)}>
				{children}
			</Tooltip>
		);
	}

	return outlookReasons.some((reason) => reason.level != null) ? (
		<TooltipInLevelWords outlookReasons={outlookReasons}>
			{children}
		</TooltipInLevelWords>
	) : (
		<TooltipInTermWords outlookReasons={outlookReasons}>
			{children}
		</TooltipInTermWords>
	);
};
