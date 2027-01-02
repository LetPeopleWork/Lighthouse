/** A type a level lists; `onBothLevels` is true when the connection maps it onto both levels, which is allowed and warned about. */
export interface IMappedType {
	name: string;
	onBothLevels: boolean;
}

/**
 * One level's shared defaults. A setting the level does not offer is absent; one it offers but that is not set is null.
 */
export interface ILevelDefaults {
	parentSources?:
		| {
				kind: "TrackerParent" | "AdditionalField";
				additionalFieldDefinitionId?: number | null;
		  }[]
		| null;
	estimation?: {
		additionalFieldDefinitionId?: number | null;
		unit?: string | null;
		useNonNumericEstimation?: boolean | null;
		estimationCategoryValues?: string[] | null;
	} | null;
	dependencyField?: number | null;
	sizeEstimateField?: number | null;
	featureOwnerField?: number | null;
}

/**
 * One level of a connection's mapping. `level` is the number of the level (1, 2); `unitCount` is how many units of
 * the level are on the connection and could read a type mapped here; `types` are in the order and spelling the level lists them.
 */
export interface IMappedLevel {
	level: number;
	unitCount: number;
	types: IMappedType[];
	defaults?: ILevelDefaults;
	defaultsVersion?: string;
	writeBackScope?: "Team" | "Portfolio";
}

/**
 * How one connection's item types are mapped onto the levels. `version` is opaque and goes back with every write,
 * so a write is refused when the mapping moved since it was read.
 */
export interface IConnectionMapping {
	connectionId: number;
	usesItemTypes: boolean;
	version: string;
	levels: IMappedLevel[];
}

/** A unit that ticks a type, named by the number of its level and its id, since ids overlap between levels. */
export interface IUnitReading {
	level: number;
	id: number;
	name: string;
}

/** A level lists each item type once whatever its case, so two spellings that differ only in case name one type. */
export const itemTypeSpellingKey = (name: string): string => name.toLowerCase();

/** A unit as a removal names the ones the admin confirmed. */
export interface IUnitKey {
	level: number;
	id: number;
}
