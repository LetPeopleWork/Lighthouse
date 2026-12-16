/** Whose Features a list shows: an upper unit's at its own level, or the ones a Team works on. */
export type FeatureListOwner =
	| { kind: "upper"; level: number; id: number }
	| { kind: "team"; id: number };
