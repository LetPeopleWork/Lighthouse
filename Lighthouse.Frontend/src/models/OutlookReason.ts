import { z } from "zod";

export const OutlookReasonSchema = z.object({
	kind: z.enum([
		"TeamHasNoForecast",
		"ItemHasNoWorkItems",
		"ItemHasNoChildren",
	]),
	count: z.number(),
	names: z.array(z.string()).optional().default([]),
});

export type IOutlookReason = z.infer<typeof OutlookReasonSchema>;
