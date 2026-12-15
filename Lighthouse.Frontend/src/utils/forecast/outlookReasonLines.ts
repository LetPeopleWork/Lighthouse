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

/** The item words of a level and of the level right below it, as the organisation named them. */
export interface LevelItemWords {
	itemSingular: string;
	itemPlural: string;
	below?: { itemSingular: string; itemPlural: string };
}

const lineOf = (
	reason: IOutlookReason,
	words: OutlookReasonWords,
	levelWords: (level: number) => LevelItemWords | undefined,
): string => {
	const named =
		reason.level === null || reason.level === undefined
			? undefined
			: levelWords(reason.level);
	const items = named
		? plural(reason.count, named.itemSingular, named.itemPlural)
		: plural(reason.count, words.feature, words.features);
	const verb = plural(reason.count, "has", "have");
	const itemsBelow = named?.below?.itemPlural;

	switch (reason.kind) {
		case "TeamHasNoForecast":
			return reason.names.length > 0
				? cannotForecastReason(reason.names)
				: `No throughput history for ${reason.count} ${plural(reason.count, words.team, words.teams)}.`;
		case "ItemHasNoWorkItems":
			return `${reason.count} ${items} ${verb} no ${itemsBelow ?? words.workItems}.`;
		case "ItemHasNoChildren":
			return itemsBelow
				? `${reason.count} ${items} ${verb} no ${itemsBelow}.`
				: `${reason.count} ${items} ${verb} no items below ${plural(reason.count, "it", "them")}.`;
	}
};

/** One line per reason kind, in the tenant's words, for the tooltip of a missing date. */
export const outlookReasonLines = (
	reasons: IOutlookReason[],
	words: OutlookReasonWords,
	levelWords: (level: number) => LevelItemWords | undefined = () => undefined,
): string[] => reasons.map((reason) => lineOf(reason, words, levelWords));
