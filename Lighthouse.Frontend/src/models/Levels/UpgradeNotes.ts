/**
 * A unit that reads no Work Item types and so is not refreshed. `level` is the number of the level
 * the unit's settings page is found by. `connectionName` is null when the unit's connection no longer exists.
 */
export interface INeedsItemTypesNote {
	level: number;
	unitId: number;
	unitName: string;
	connectionName: string | null;
}

/** A type a connection lists on both levels, in the mapping's spelling; it is dismissed by connection and type. */
export interface ITypeOnBothLevelsNote {
	connectionId: number;
	connectionName: string;
	type: string;
}

/** An item the upgrade gave to another upper unit, with the active Deliveries of the losing unit it left. */
export interface IMovedItemNote {
	referenceId: string;
	itemName: string;
	lostByName: string;
	holderName: string;
	leftDeliveries: string[];
}

/** What the upgrade left for a System Admin to act on or know. */
export interface IUpgradeNotes {
	needsItemTypes: INeedsItemTypesNote[];
	typesOnBothLevels: ITypeOnBothLevelsNote[];
	movedItems: IMovedItemNote[];
}
