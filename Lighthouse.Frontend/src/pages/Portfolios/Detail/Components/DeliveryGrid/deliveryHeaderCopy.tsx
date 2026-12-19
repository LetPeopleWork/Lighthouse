import AutoModeIcon from "@mui/icons-material/AutoMode";
import LinkIcon from "@mui/icons-material/Link";
import TouchAppIcon from "@mui/icons-material/TouchApp";
import { Chip } from "@mui/material";
import type React from "react";
import { CannotForecastTooltip } from "../../../../../components/Common/Forecasts/CannotForecastTooltip";
import { ForecastLevel } from "../../../../../components/Common/Forecasts/ForecastLevel";
import type { Delivery } from "../../../../../models/Delivery";
import {
	CANNOT_FORECAST_SHORT,
	cannotBeForecast,
} from "../../../../../utils/forecast/cannotForecast";
import { formatLikelihood } from "../../../../../utils/forecast/formatLikelihood";
import { INSUFFICIENT_FORECAST_DATA_SHORT } from "../../../../../utils/forecast/insufficientForecastData";
import { isForecastDataInsufficient } from "../../../../../utils/forecast/isForecastDataInsufficient";
import { jointLikelihoodLabel } from "../../../../../utils/forecast/jointLikelihoodLabel";
import DeliveryPublishRefusedNotice from "./DeliveryPublishRefusedNotice";
import DeliverySourceUnavailableNotice from "./DeliverySourceUnavailableNotice";
import type { DeliveryItemWords } from "./useDeliveryItemWords";

/**
 * The marker beside a Delivery's name, and the sentence a pointer gets for it. Out here rather than
 * inline because the component is at Sonar's cognitive-complexity limit and every branch left in it
 * costs one — but also because this is a lookup, not part of rendering: three ways a Delivery's
 * Features can have been chosen, and one suffix for the reader who is allowed to undo the third.
 */
export function howTheFeaturesWereChosen({
	isSourceBound,
	isRuleBased,
	canUnbind,
	sourceLabel,
	featuresTerm,
}: {
	isSourceBound: boolean;
	isRuleBased: boolean;
	canUnbind: boolean;
	sourceLabel: string;
	featuresTerm: string;
}): { Icon: typeof TouchAppIcon; hint: string } {
	const chosen = (() => {
		if (isSourceBound) {
			return { Icon: LinkIcon, hint: `Bound to ${sourceLabel}` };
		}

		if (isRuleBased) {
			return {
				Icon: AutoModeIcon,
				hint: `Rule-Based: ${featuresTerm} automatically update based on rules`,
			};
		}

		return { Icon: TouchAppIcon, hint: `Manual: ${featuresTerm} are fixed` };
	})();

	return canUnbind
		? { ...chosen, hint: `${chosen.hint} — click to stop following` }
		: chosen;
}

/**
 * Everything a Delivery has to say about the source it follows before the row itself is read. Both
 * notices can stand at once and each sends the reader somewhere different: one says the values below
 * are frozen because nothing is maintaining them, the other says the Delivery is perfectly healthy and
 * one optional thing it does elsewhere did not happen.
 *
 * Out here rather than inline because the component below is at Sonar's cognitive-complexity limit and
 * every branch left in it costs one - but also because this is a statement about the binding, not part
 * of rendering the Delivery.
 */
export const WhatIsWrongWithTheSource: React.FC<{
	delivery: Delivery;
	isSourceBound: boolean;
	sourceLabel: string;
	deliveryTerm: string;
	onUnbind?: () => void;
}> = ({ delivery, isSourceBound, sourceLabel, deliveryTerm, onUnbind }) => (
	<>
		{isSourceBound && delivery.sourceUnavailableReason !== null && (
			<DeliverySourceUnavailableNotice
				reason={delivery.sourceUnavailableReason}
				sourceLabel={sourceLabel}
				lastSyncedOn={delivery.sourceLastSyncedOn}
				onUnbind={onUnbind}
			/>
		)}
		{isSourceBound && delivery.lastPublishRefusalReason !== null && (
			<DeliveryPublishRefusedNotice
				reason={delivery.lastPublishRefusalReason}
				sourceLabel={sourceLabel}
				refusedOn={delivery.lastPublishRefusedOn}
				deliveryTerm={deliveryTerm}
			/>
		)}
	</>
);

/**
 * The count of the Delivery's items in its level's word, with its child items one level below counted in brackets.
 * Nothing until the level's words are read, so a count never stands beside a word that is not this level's.
 */
export function howManyItemsTheDeliveryHolds(
	delivery: Delivery,
	words: DeliveryItemWords,
): string {
	if (words.status !== "ready") {
		return "";
	}

	const count = delivery.getFeatureCount();
	const itemWord = count === 1 ? words.itemSingular : words.itemPlural;
	return `${count} ${itemWord} (${delivery.totalWork} ${words.childItemsPlural})`;
}

/**
 * What the header chip says about the Delivery as a whole. The three answers are mutually exclusive
 * and ordered: no forecast at all beats not enough history, which beats the number itself.
 */
export function whatTheHeaderChipSays({
	delivery,
	featuresTerm,
	cannotBeForecast: deliveryCannotBeForecast,
	hasInsufficientData,
}: {
	delivery: Delivery;
	featuresTerm: string;
	cannotBeForecast: boolean;
	hasInsufficientData: boolean;
}): string {
	if (deliveryCannotBeForecast || delivery.likelihoodPercentage === null) {
		return CANNOT_FORECAST_SHORT;
	}

	if (hasInsufficientData) {
		return INSUFFICIENT_FORECAST_DATA_SHORT;
	}

	return jointLikelihoodLabel({
		term: featuresTerm,
		date: delivery.getFormattedDate(),
		value: formatLikelihood(delivery.likelihoodPercentage, {
			hasRemainingWork: delivery.remainingWork > 0,
			precision: "round",
		}),
	});
}

/** The header chip of a Delivery: its joint chance coloured by level, with the reasons when it cannot be forecast. */
export const DeliveryForecastChip: React.FC<{
	delivery: Delivery;
	featuresTerm: string;
}> = ({ delivery, featuresTerm }) => {
	const forecastLevel = new ForecastLevel(delivery.likelihoodPercentage);

	const teamsWithoutForecast = delivery.teamsWithoutForecast ?? [];
	const deliveryLikelihood = delivery.likelihoodPercentage;
	const deliveryCannotBeForecast =
		cannotBeForecast({
			teamsWithoutForecast,
			outlookReasons: delivery.outlookReasons,
		}) || deliveryLikelihood === null;

	const hasInsufficientData = isForecastDataInsufficient({
		hasRemainingWork: delivery.remainingWork > 0,
		hasSufficientData: delivery.hasSufficientData,
	});
	const likelihoodLabel = whatTheHeaderChipSays({
		delivery,
		featuresTerm,
		cannotBeForecast: deliveryCannotBeForecast,
		hasInsufficientData,
	});
	const likelihoodChip = (
		<Chip
			label={likelihoodLabel}
			size="small"
			sx={{
				bgcolor: forecastLevel.color,
				color: "#fff",
				fontWeight: "bold",
			}}
		/>
	);
	return deliveryCannotBeForecast ? (
		<CannotForecastTooltip
			outlookReasons={delivery.outlookReasons}
			teamsWithoutForecast={teamsWithoutForecast}
			describeChild
		>
			<span>{likelihoodChip}</span>
		</CannotForecastTooltip>
	) : (
		likelihoodChip
	);
};
