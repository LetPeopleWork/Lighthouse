import { useLevelItemWords } from "../../../../../hooks/useLevelItemWords";
import { useLevels } from "../../../../../hooks/useLevels";
import { useWords } from "../../../../../hooks/useWords";
import type { ItemWords } from "../../../../../models/Levels/ItemWords";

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

const ready = (words: ItemWords): DeliveryItemWords => ({
	status: "ready",
	itemSingular: words.itemSingular,
	itemPlural: words.itemPlural,
	childItemsPlural: words.childItemPlural,
});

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
	const { featureItem } = useWords();

	if (level === undefined) {
		return ready(featureItem);
	}

	if (levels.answer === undefined) {
		return { status: levels.isFailed ? "failed" : "loading" };
	}

	return ready(itemWordsOf(level));
};
