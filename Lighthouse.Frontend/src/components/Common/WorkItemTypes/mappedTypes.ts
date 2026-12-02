/** The board's types split into those the level lists, in the level's spelling, and those it does not. */
export interface BoardTypesPartition {
	ticked: string[];
	named: string[];
}

/** The ticked types the new connection lists on the level, and those it does not. */
export interface ConnectionChangeOutcome {
	kept: string[];
	dropped: string[];
}

export const partitionBoardTypes: (
	boardTypes: readonly string[],
	levelTypes: readonly string[],
) => BoardTypesPartition = () => ({ ticked: [], named: [] });

export const keepMappedTypes: (
	tickedTypes: readonly string[],
	levelTypes: readonly string[],
) => ConnectionChangeOutcome = () => ({ kept: [], dropped: [] });
