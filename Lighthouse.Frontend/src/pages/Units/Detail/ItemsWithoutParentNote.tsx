import type React from "react";

interface ItemsWithoutParentNoteProps {
	/** How many of the unit's items have no parent on the next level up; absent while that is not known. */
	count: number | null | undefined;
}

/** Says how many of a unit's items have no parent on the next level up. */
const ItemsWithoutParentNote: React.FC<ItemsWithoutParentNoteProps> = () =>
	null;

export default ItemsWithoutParentNote;
