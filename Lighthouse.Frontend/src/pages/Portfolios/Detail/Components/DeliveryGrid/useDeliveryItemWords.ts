import { useLevelItemWords } from "../../../../../hooks/useLevelItemWords";
import { useLevels } from "../../../../../hooks/useLevels";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import { useTerminology } from "../../../../../services/TerminologyContext";

/** The words a Delivery's grid and header name its items by: the level's own, and those of its child items one level below. */
export type DeliveryItemWords =
	| { status: "loading" }
	| { status: "failed" }
	| {
			status: "ready";
			itemSingular: string;
			itemPlural: string;
			childItemsPlural: string;
	  };

/** What a Delivery shows in place of its item words while they are not read: nothing. */
export const NO_ITEM_WORDS = {
	itemSingular: "",
	itemPlural: "",
	childItemsPlural: "",
} as const;

/**
 * The item words of the Delivery's level. They are only known once the levels are read, so until then the reader
 * gets no word at all rather than the Feature term, which is not this level's word. A caller that names no level
 * gets the Terminology words.
 */
export const useDeliveryItemWords = (
	level: number | undefined,
): DeliveryItemWords => {
	const levels = useLevels();
	const itemWordsOf = useLevelItemWords();
	const { getTerm } = useTerminology();
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);

	if (level === undefined) {
		return {
			status: "ready",
			itemSingular: getTerm(TERMINOLOGY_KEYS.FEATURE),
			itemPlural: getTerm(TERMINOLOGY_KEYS.FEATURES),
			childItemsPlural: workItemsTerm,
		};
	}

	if (levels.answer === undefined) {
		return { status: levels.isFailed ? "failed" : "loading" };
	}

	const words = itemWordsOf(level);
	return {
		status: "ready",
		itemSingular: words.itemSingular,
		itemPlural: words.itemPlural,
		childItemsPlural: words.sizedBy?.plural ?? workItemsTerm,
	};
};
