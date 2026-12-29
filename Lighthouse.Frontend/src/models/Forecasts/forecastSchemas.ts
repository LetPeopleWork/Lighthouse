import { z } from "zod";

// Backend serialises absent optional strings as JSON null (not omitted), so these
// must accept null; normalise to undefined to keep the `string | undefined` contract.
const optionalString = z
	.string()
	.nullish()
	.transform((value) => value ?? undefined);

export const WhenForecastSchema = z.object({
	probability: z.number(),
	expectedDate: z.coerce.date(),
	filterApplied: z.boolean().optional(),
	excludedSummary: optionalString,
	beyondHorizon: z.boolean().optional(),
	horizonYears: z.number().nullable().optional(),
});
