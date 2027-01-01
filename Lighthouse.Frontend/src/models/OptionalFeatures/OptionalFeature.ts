import { z } from "zod";

export interface IOptionalFeature {
	name: string;
	key: string;
	description: string;
	enabled: boolean;
	isPremium: boolean;
	isPreview: boolean;
}

export const OptionalFeatureSchema = z.object({
	name: z.string(),
	key: z.string(),
	description: z.string(),
	enabled: z.boolean(),
	isPremium: z.boolean(),
	isPreview: z.boolean(),
});
