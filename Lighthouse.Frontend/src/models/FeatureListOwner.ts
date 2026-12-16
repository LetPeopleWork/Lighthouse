/** Whose Features a list shows: an upper unit's, or the ones a Team works on. */
export type FeatureListOwner =
	| { kind: "upper"; id: number }
	| { kind: "team"; id: number };
