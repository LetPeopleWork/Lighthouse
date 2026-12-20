import { z } from "zod";
import { FeatureSchema, type IFeature } from "./Feature";

/** How the list arrives from the backend; the rows are turned into Features once they are checked. */
export const FeatureListSchema = z.object({
	features: z.array(FeatureSchema),
	parents: z.array(
		z.object({ referenceId: z.string(), name: z.string(), url: z.string() }),
	),
	activeWork: z.array(
		z.object({ teamId: z.number(), featureReferenceIds: z.array(z.string()) }),
	),
	heldElsewhere: z
		.array(
			z.object({ referenceId: z.string(), holderName: z.string().nullable() }),
		)
		.default([]),
	withoutParent: z.number().nullish(),
	activeThroughUnreadableTeams: z.array(z.string()).default([]),
});

/** A parent the list's rows point at, named so the list does not have to read it separately. */
export interface IFeatureListParent {
	referenceId: string;
	name: string;
	url: string;
}

/** The Features one Team is working on right now, among the list's rows. */
export interface IFeatureListActiveWork {
	teamId: number;
	featureReferenceIds: string[];
}

/** An item the upper unit's query returns that another unit holds; no holder name when the reader may not read it. */
export interface IItemHeldElsewhere {
	referenceId: string;
	holderName: string | null;
}

/** Everything a Features tab shows, in one answer. */
export interface IFeatureList {
	features: IFeature[];
	parents: IFeatureListParent[];
	activeWork: IFeatureListActiveWork[];
	heldElsewhere?: IItemHeldElsewhere[];
	/** How many of the items have no parent on the next level up; absent while that is not known. */
	withoutParent?: number | null;
	/** The reference ids of the items a Team the reader may not see is working on; that Team is never named. */
	activeThroughUnreadableTeams?: string[];
}
