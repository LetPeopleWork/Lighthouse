import { z } from "zod";

/** A list as far as the reader may open it, and how many entries were left out of it. */
export interface OpenToReader<T> {
	items: T[];
	hiddenCount: number;
}

/**
 * Reads such a list as it arrives. Without the number, a shortened list would pass for the whole, so
 * an answer that does not carry it is refused rather than read as "nothing left out".
 */
export const openToReaderSchema = <T>() =>
	z.object({
		items: z.array(z.custom<T>()),
		hiddenCount: z.int().nonnegative(),
	});
