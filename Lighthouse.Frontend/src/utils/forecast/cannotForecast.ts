export const CANNOT_FORECAST_SHORT = "Cannot forecast";

import type { IOutlookReason } from "../../models/OutlookReason";

export type CannotForecastInput = {
	teamsWithoutForecast?: string[];
	outlookReasons?: IOutlookReason[];
};

/**
 * A feature is done only when every contributing team is done, so a team with no throughput history
 * leaves no honest distribution to forecast from (ADR-112). This outranks the insufficient-data
 * signal: that one says the forecast rests on thin history, this one says there is no forecast.
 */
export function cannotBeForecast({
	teamsWithoutForecast,
	outlookReasons,
}: CannotForecastInput): boolean {
	return (
		(teamsWithoutForecast?.length ?? 0) > 0 || (outlookReasons?.length ?? 0) > 0
	);
}

/**
 * The reasons that are about Teams, counting also a Team the reader may not read and is not named to them. An answer
 * that only names the Teams gives the same reason, made from the names.
 */
export function teamReasonsOf({
	teamsWithoutForecast = [],
	outlookReasons = [],
}: CannotForecastInput): IOutlookReason[] {
	const sent = outlookReasons.filter(
		(reason) => reason.kind === "TeamHasNoForecast" && reason.count > 0,
	);
	if (sent.length > 0 || teamsWithoutForecast.length === 0) {
		return sent;
	}

	return [
		{
			kind: "TeamHasNoForecast",
			count: teamsWithoutForecast.length,
			names: teamsWithoutForecast,
		},
	];
}

/** Whether a Team without a forecast is the reason, named or only counted; an item that is merely empty is not. */
export function isHeldBackByATeam(input: CannotForecastInput): boolean {
	return teamReasonsOf(input).length > 0;
}

export function cannotForecastReason(teamsWithoutForecast: string[]): string {
	if (teamsWithoutForecast.length === 0) {
		return "";
	}

	const teams = new Intl.ListFormat("en", {
		style: "long",
		type: "conjunction",
	}).format(teamsWithoutForecast);

	return `No throughput history for ${teams}.`;
}
