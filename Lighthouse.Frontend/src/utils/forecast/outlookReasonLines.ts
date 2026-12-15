import type { IOutlookReason } from "../../models/OutlookReason";
import { cannotForecastReason } from "./cannotForecast";

export interface OutlookReasonWords {
	feature: string;
	features: string;
	workItems: string;
	team: string;
	teams: string;
}

const plural = (count: number, one: string, many: string): string =>
	count === 1 ? one : many;

const lineOf = (reason: IOutlookReason, words: OutlookReasonWords): string => {
	const items = plural(reason.count, words.feature, words.features);
	const verb = plural(reason.count, "has", "have");

	switch (reason.kind) {
		case "TeamHasNoForecast":
			return reason.names.length > 0
				? cannotForecastReason(reason.names)
				: `No throughput history for ${reason.count} ${plural(reason.count, words.team, words.teams)}.`;
		case "ItemHasNoWorkItems":
			return `${reason.count} ${items} ${verb} no ${words.workItems}.`;
		case "ItemHasNoChildren":
			return `${reason.count} ${items} ${verb} no items below ${plural(reason.count, "it", "them")}.`;
	}
};

/** One line per reason kind, in the tenant's words, for the tooltip of a missing date. */
export const outlookReasonLines = (
	reasons: IOutlookReason[],
	words: OutlookReasonWords,
): string[] => reasons.map((reason) => lineOf(reason, words));
