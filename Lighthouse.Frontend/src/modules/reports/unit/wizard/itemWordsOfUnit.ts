import { useLevelItemWords } from "../../../../hooks/useLevelItemWords";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { useTerminology } from "../../../../services/TerminologyContext";
import type { IReportOwner } from "../../models/Report";
import { roleOfOwner } from "../reportOwner";

/** What the charts of a unit call the items they show. */
export interface ItemWordsOfUnit {
	readonly items: string;
	/** The items whose size is measured: on the lowest level those its Work Items belong to, above it the unit's own. */
	readonly sizedItems: string;
}

export const itemWordsOfUnit = (
	owner: IReportOwner,
	itemPlural: string,
	getTerm: (key: string) => string,
): ItemWordsOfUnit => ({
	items: itemPlural,
	sizedItems:
		roleOfOwner(owner) === "leaf"
			? getTerm(TERMINOLOGY_KEYS.FEATURES)
			: itemPlural,
});

export const useItemWordsOfUnit = (owner: IReportOwner): ItemWordsOfUnit => {
	const { getTerm } = useTerminology();
	const { itemPlural } = useLevelItemWords()(owner.level);
	return itemWordsOfUnit(owner, itemPlural, getTerm);
};
