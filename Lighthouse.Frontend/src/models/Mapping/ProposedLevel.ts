/**
 * The types a new connection of a tracker starts with on one level, as the proposal answers them and as the
 * admin's chosen lists are sent back: `level` is the number of the level, `types` the type names in order.
 */
export interface IProposedLevel {
	level: number;
	types: string[];
}
