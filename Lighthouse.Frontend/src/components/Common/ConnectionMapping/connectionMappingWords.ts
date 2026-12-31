import { nameOfTracker } from "../../../models/WorkTracking/nameOfTracker";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";

export const COULD_NOT_LOAD_THE_MAPPING = "Could not load the mapping.";

const possessive = (unit: string) => `${unit}'s`;

/** What the tab says about a type that the connection maps onto both levels, once under the level rows. */
export const typeOnBothLevelsLine = (
	type: string,
	unitSingulars: readonly string[],
): string => {
	const whose = unitSingulars.map(possessive).join(" and ");
	return `${type} is on two levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each ${whose} query decides which ${type} items it reads.`;
};

export const couldReadItLine = (unitCount: number, unitPlural: string) =>
	`${unitCount} ${unitPlural} on this connection could read it. None reads it until it is ticked.`;

export const tickItAgainLine = (unitPlural: string) =>
	`To move it to another level, ${unitPlural} must tick it again there.`;

export const alreadyOnThisLevelLine = (type: string) =>
	`${type} is already on this level.`;

export const NEEDS_A_NAME = "Needs a name";

export const nothingToMapLine = (tracker: WorkTrackingSystemType) =>
	`${nameOfTracker(tracker)} does not use types; nothing to map.`;
