import type { IMovedItemNote } from "../../../models/Levels/UpgradeNotes";

/** The organisation's words the line about a moved item uses. */
export interface MovedItemWords {
	upperUnit: string;
	delivery: string;
	deliveries: string;
}

/** What the Configuration issues box says about an item the upgrade gave to the upper unit with the lower number. */
export const movedItemSentence = (
	note: IMovedItemNote,
	words: MovedItemWords,
): string => {
	const moved = `${note.referenceId} ${note.itemName} now belongs to ${note.holderName} only. ${note.lostByName} read it too and no longer lists it (the ${words.upperUnit} with the lower number keeps it).`;
	if (note.leftDeliveries.length === 0) {
		return moved;
	}

	const delivery =
		note.leftDeliveries.length === 1 ? words.delivery : words.deliveries;
	return `${moved} Removed from ${note.lostByName}'s ${delivery}: ${note.leftDeliveries.join(", ")}.`;
};
