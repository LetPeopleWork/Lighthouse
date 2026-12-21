import type { ILevelDefaults } from "../../../models/Mapping/ConnectionMapping";

/** What an admin sends for one level's defaults; a setting left out is kept as stored. */
export type ILevelDefaultsEdit = ILevelDefaults;

/** The settings a level can hold, by the member that carries each one. */
export type LevelDefaultSetting = keyof ILevelDefaults;

/** One row of a level's defaults block: the setting, what the level holds for it, and the member it is saved as. */
export interface ILevelDefaultRow {
	member: LevelDefaultSetting;
	setting: string;
	value: string;
}

/** The order the Connection mapping tab shows a level's settings in. */
const SHOWN_IN_ORDER: LevelDefaultSetting[] = [
	"parentSources",
	"estimation",
	"sizeEstimateField",
	"featureOwnerField",
	"dependencyField",
];

/** How the admin knows each setting; the feature owner is named in the instance's own word for a Feature. */
export const settingName = (
	member: LevelDefaultSetting,
	featureTerm = "Feature",
): string =>
	({
		parentSources: "Parent sources",
		estimation: "Estimation",
		sizeEstimateField: "Size Estimate",
		featureOwnerField: `${featureTerm} Owner`,
		dependencyField: "Dependency",
	})[member];

const NOT_SET = "None";

const fieldName = (
	id: number | null | undefined,
	fieldNames: Record<number, string>,
): string =>
	id === null || id === undefined
		? NOT_SET
		: (fieldNames[id] ?? `Unknown field (id ${id})`);

const shownValueOf = (
	member: LevelDefaultSetting,
	defaults: ILevelDefaults,
	fieldNames: Record<number, string>,
): string => {
	if (member === "parentSources") {
		// No list of the level's own reads the tracker's own parent.
		const list = defaults.parentSources ?? [{ kind: "TrackerParent" as const }];
		return list
			.map((entry) =>
				entry.kind === "TrackerParent"
					? "Parent"
					: fieldName(entry.additionalFieldDefinitionId, fieldNames),
			)
			.join(", ");
	}
	if (member === "estimation") {
		const bundle = defaults.estimation;
		if (!bundle || bundle.additionalFieldDefinitionId == null) {
			return NOT_SET;
		}
		const name = fieldName(bundle.additionalFieldDefinitionId, fieldNames);
		return bundle.unit ? `${name} (${bundle.unit})` : name;
	}
	return fieldName(defaults[member], fieldNames);
};

/** A row for every setting the level holds, a held one that is not set included; a member left out is not held. */
export function rowsOfLevel(
	defaults: ILevelDefaults | undefined,
	fieldNames: Record<number, string>,
	featureTerm = "Feature",
): ILevelDefaultRow[] {
	if (defaults === undefined) {
		return [];
	}
	return SHOWN_IN_ORDER.filter((member) => member in defaults).map(
		(member) => ({
			member,
			setting: settingName(member, featureTerm),
			value: shownValueOf(member, defaults, fieldNames),
		}),
	);
}

const listText = (list: ILevelDefaults["parentSources"]): string =>
	JSON.stringify(
		(list ?? []).map((entry) => [
			entry.kind,
			entry.additionalFieldDefinitionId ?? null,
		]),
	);

/** Whether a save now lists several parent sources where the level held fewer or other ones. */
export function savedSeveralParentSources(
	stored: ILevelDefaults | undefined,
	sent: ILevelDefaultsEdit,
): boolean {
	const list = sent.parentSources;
	if (!list || list.length < 2) {
		return false;
	}
	return listText(list) !== listText(stored?.parentSources);
}
