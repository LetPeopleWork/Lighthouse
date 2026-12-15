import { z } from "zod";

export const OutlookReasonSchema = z.object({
	kind: z.enum([
		"TeamHasNoForecast",
		"ItemHasNoWorkItems",
		"ItemHasNoChildren",
	]),
	count: z.number(),
	names: z.array(z.string()).optional().default([]),
	// The number of the level the items of an item reason sit on; absent for a Team reason.
	level: z.number().nullish(),
});

export type IOutlookReason = z.infer<typeof OutlookReasonSchema>;
