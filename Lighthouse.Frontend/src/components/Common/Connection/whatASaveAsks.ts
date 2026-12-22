import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { IConnectionUsage } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { WhyUpdate } from "./UpdateQuestion";

// Stored values and rules are keyed by a field's id, so a field that comes back under a new id is a
// change even when its name and reference are the same. The order of the list still does not matter.
const whatTheFieldsLoad = (fields: IAdditionalFieldDefinition[]): string =>
	fields
		.map((field) =>
			JSON.stringify([field.id, field.displayName, field.reference]),
		)
		.sort((a, b) => a.localeCompare(b))
		.join("\n");

export const fieldsChangedSince = (
	loaded: IAdditionalFieldDefinition[],
	current: IAdditionalFieldDefinition[],
): boolean => whatTheFieldsLoad(loaded) !== whatTheFieldsLoad(current);

const isUsed = (usage: IConnectionUsage): boolean =>
	usage.teams + usage.portfolios > 0;

// A changed Additional Field fills in only once everyone on the connection has been updated.
export const whyUpdate = (
	fieldsChanged: boolean,
	usage: IConnectionUsage,
): WhyUpdate | null =>
	fieldsChanged && isUsed(usage)
		? {
				because: "fields",
				teams: usage.teams,
				portfolios: usage.portfolios,
			}
		: null;
