import { z } from "zod";
import { NamedCycleTimeValueSchema } from "./Metrics/NamedCycleTime";
import type { IWorkItem } from "./WorkItem";

// The dialog reads the epoch as "no such day", so a child that has not started or closed gets it.
const DayOrEpochSchema = z.coerce
	.date()
	.nullable()
	.transform((day) => day ?? new Date(0));

const ChildItemSchema = z.object({
	name: z.string(),
	id: z.number(),
	state: z.string(),
	stateCategory: z.enum(["Unknown", "ToDo", "Doing", "Done"]),
	type: z.string(),
	referenceId: z.string(),
	url: z.string().nullable(),
	startedDate: DayOrEpochSchema,
	closedDate: DayOrEpochSchema,
	startedDay: z.string().nullish(),
	closedDay: z.string().nullish(),
	currentStateEnteredDay: z.string().nullish(),
	cycleTime: z.number(),
	namedCycleTimes: z.array(NamedCycleTimeValueSchema).optional(),
	workItemAge: z.number(),
	parentWorkItemReference: z.string(),
	isBlocked: z.boolean(),
	blockedSince: z
		.string()
		.nullish()
		.transform((since) => since ?? undefined),
	currentStateEnteredAt: z.coerce.date().nullish(),
	approximate: z.boolean().optional(),
	estimate: z
		.object({
			value: z.number().nullable(),
			displayValue: z.string().nullable(),
			unit: z.string().nullable(),
		})
		.nullish(),
});

/** How the children of an item arrive from the backend. */
export const ItemChildrenSchema = z.object({
	items: z.array(ChildItemSchema),
	hiddenCount: z.int().nonnegative(),
});

/** What lies directly below an item: the children the reader may open, and how many were left out. */
export interface ItemChildren {
	items: IWorkItem[];
	hiddenCount: number;
}
