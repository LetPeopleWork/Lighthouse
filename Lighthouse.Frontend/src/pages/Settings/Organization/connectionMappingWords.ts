import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";

export const COULD_NOT_LOAD_THE_MAPPING = "Could not load the mapping.";

/** What the tab says about a type that the connection maps onto both levels, once under the level rows. */
const possessive = (unit: string) => `${unit}'s`;

export const typeOnBothLevelsLine = (
	type: string,
	unitSingulars: readonly string[],
): string => {
	const whose = unitSingulars.map(possessive).join(" and ");
	return `${type} is on both levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each ${whose} query decides which ${type} items it reads.`;
};

export const couldReadItLine = (unitCount: number, unitPlural: string) =>
	`${unitCount} ${unitPlural} on this connection could read it. None reads it until it is ticked.`;

export const tickItAgainLine = (unitPlural: string) =>
	`To move it to another level, ${unitPlural} must tick it again there.`;

export const alreadyOnThisLevelLine = (type: string) =>
	`${type} is already on this level.`;

export const NEEDS_A_NAME = "Needs a name";

/** A connection with an address is named by the host of it; one without, such as a CSV connection, by its name. */
export const subTabNameOf = (
	connection: IWorkTrackingSystemConnection,
): string => {
	const address = connection.options.find(
		(option) => option.key === "url",
	)?.value;
	if (!address) {
		return connection.name;
	}
	try {
		return new URL(address).host || connection.name;
	} catch {
		return connection.name;
	}
};
