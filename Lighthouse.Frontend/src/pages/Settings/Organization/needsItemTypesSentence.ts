import type { INeedsItemTypesNote } from "../../../models/Levels/UpgradeNotes";

/** What the Configuration issues box says about a unit that reads no types, in the organisation's word for a Work Item. */
export const needsItemTypesSentence = (
	note: Pick<INeedsItemTypesNote, "unitName" | "connectionName">,
	workItem: string,
): string => {
	const unit =
		note.connectionName === null
			? note.unitName
			: `${note.unitName} (${note.connectionName})`;
	return `${unit} reads no ${workItem} types and is not refreshed until one is ticked.`;
};
