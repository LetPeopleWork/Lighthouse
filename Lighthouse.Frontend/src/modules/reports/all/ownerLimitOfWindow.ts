import type {
	IReportCreationOwner,
	OwnerLimitOf,
} from "../models/ReportsAcrossOwners";
import { ownerKeyOf } from "./OwnerStep";

/** The owners that can hold the window. */
export const holdableOwners = (
	owners: readonly IReportCreationOwner[],
	limitOf: OwnerLimitOf,
): IReportCreationOwner[] => owners.filter((owner) => limitOf(owner) === null);

/** The picked owners that can hold the window; a pick that cannot is not one. */
export const pickedOwnersOf = (
	owners: readonly IReportCreationOwner[],
	picked: ReadonlySet<string>,
	limitOf: OwnerLimitOf,
): IReportCreationOwner[] =>
	holdableOwners(owners, limitOf).filter((owner) =>
		picked.has(ownerKeyOf(owner)),
	);

/** The picks the window can still hold, as keys; the rest are dropped. */
export const picksThatCanStillHold = (
	owners: readonly IReportCreationOwner[],
	picked: ReadonlySet<string>,
	limitOf: OwnerLimitOf,
): Set<string> =>
	new Set(pickedOwnersOf(owners, picked, limitOf).map(ownerKeyOf));
