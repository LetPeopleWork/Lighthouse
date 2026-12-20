import { LEAF_UNITS_PLACE } from "../Levels/Level";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "./WorkTrackingSystemConnection";

/** What a form says when the list of connections could not be read, so an empty list is never taken for "none can fill the level". */
export const CONNECTIONS_NOT_LOADED_MESSAGE =
	"Could not load the connections. Reload the page to try again.";

type ReachOfConnection = Pick<
	IWorkTrackingSystemConnection,
	"highestFillablePlace"
>;

/**
 * Whether a connection can fill the level on a place. A connection that names no highest place fills every one,
 * which is also what a server that does not say yet means.
 */
export const fillsLevel = (
	connection: ReachOfConnection,
	place: number,
): boolean =>
	connection.highestFillablePlace == null ||
	connection.highestFillablePlace >= place;

/** The trackers that fill every level, as they are written to a person who has none of them yet. */
const TRACKERS_FILLING_EVERY_LEVEL: readonly WorkTrackingSystemType[] = [
	"Jira",
	"AzureDevOps",
	"Csv",
];

const nameOfTracker = (tracker: WorkTrackingSystemType): string => {
	switch (tracker) {
		case "AzureDevOps":
			return "Azure DevOps";
		case "Csv":
			return "CSV";
		default:
			return tracker;
	}
};

const joinedWithOr = (names: readonly string[]): string =>
	names.length < 2
		? names.join("")
		: `${names.slice(0, -1).join(", ")} or ${names.at(-1)}`;

/**
 * What the create form says when no configured connection can fill the level: which trackers reach how far, in
 * the words of the organisation's levels, and where to add one that reaches it. Only the trackers that are
 * configured are named as limited.
 */
export const noConnectionCanFillSentence = (
	configured: readonly IWorkTrackingSystemConnection[],
	levelWord: string,
	wordOfPlace: (place: number) => string,
): string => {
	const reachOfTracker = new Map<WorkTrackingSystemType, number>();
	for (const connection of configured) {
		if (connection.highestFillablePlace != null) {
			reachOfTracker.set(
				connection.workTrackingSystem,
				connection.highestFillablePlace,
			);
		}
	}

	const reaches = [...reachOfTracker]
		.sort(([, first], [, second]) => first - second)
		.map(([tracker, place]) =>
			place === LEAF_UNITS_PLACE
				? `${nameOfTracker(tracker)} fills only the ${wordOfPlace(place)} level`
				: `${nameOfTracker(tracker)} up to the ${wordOfPlace(place)} level`,
		);

	const whatTheyFill =
		reaches.length > 0 ? ` Of your trackers, ${reaches.join(" and ")}.` : "";
	const toAdd = joinedWithOr(TRACKERS_FILLING_EVERY_LEVEL.map(nameOfTracker));
	return `No connection can fill the ${levelWord} level.${whatTheyFill} Add a ${toAdd} connection under Settings > Connections.`;
};
