import { graphql } from "../../../generated";
import type {
	IConnectionMapping,
	IUnitKey,
	IUnitReading,
} from "../../../models/Mapping/ConnectionMapping";
import type { IProposedLevel } from "../../../models/Mapping/ProposedLevel";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { trackerNamed } from "../../../services/Api/connectionAnswers";
import { failWhenRefused } from "../refusedChange";
import { defaultsFromAnswer } from "./levelDefaultsOperations";

const connectionMappingQuery = graphql(`
	query ConnectionMapping($connectionId: Int!) {
		connectionMapping(connectionId: $connectionId) {
			connectionId
			usesItemTypes
			version
			levels {
				level
				unitCount
				writesBack
				types {
					name
					onBothLevels
				}
				defaultsVersion
				offeredDefaults
				defaults {
					parentSources {
						kind
						additionalFieldId
					}
					estimation {
						additionalFieldId
						unit
						useNonNumericEstimation
						estimationCategoryValues
					}
					dependencyField
					sizeEstimateField
					featureOwnerField
				}
			}
		}
	}
`);

const mappingReadersQuery = graphql(`
	query MappingReaders($connectionId: Int!, $level: Int!, $type: String!) {
		mappingReaders(connectionId: $connectionId, level: $level, type: $type) {
			level
			number
			name
		}
	}
`);

const itemTypeProposalsQuery = graphql(`
	query ItemTypeProposals($tracker: Tracker!) {
		itemTypeProposals(tracker: $tracker) {
			level
			types
		}
	}
`);

const addItemTypeMutation = graphql(`
	mutation AddItemType($connectionId: Int!, $level: Int!, $type: String!, $version: String!) {
		addItemType(connectionId: $connectionId, level: $level, type: $type, version: $version) {
			refusal {
				reason
				message
			}
		}
	}
`);

const removeItemTypeMutation = graphql(`
	mutation RemoveItemType($connectionId: Int!, $level: Int!, $type: String!, $version: String!, $confirmedUnits: [UnitKey!]!) {
		removeItemType(connectionId: $connectionId, level: $level, type: $type, version: $version, confirmedUnits: $confirmedUnits) {
			refusal {
				reason
				message
			}
		}
	}
`);

const setStartingTypesMutation = graphql(`
	mutation SetStartingTypes($connectionId: Int!, $levels: [StartingTypes!]!) {
		setStartingTypes(connectionId: $connectionId, levels: $levels) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readMapping = async (
	connectionId: number,
): Promise<IConnectionMapping> => {
	const { connectionMapping } = await askGraphQl(connectionMappingQuery, {
		connectionId,
	});
	return {
		...connectionMapping,
		levels: connectionMapping.levels.map(
			({
				level,
				unitCount,
				writesBack,
				types,
				defaultsVersion,
				...answered
			}) => ({
				level,
				unitCount,
				types: types.map((type) => ({ ...type })),
				defaults: defaultsFromAnswer(answered),
				defaultsVersion: defaultsVersion ?? undefined,
				writeBackScope: writesBack ? writeBackScopeOf(level) : undefined,
			}),
		),
	};
};

/** A unit as an answer names it: its `number` is the id the app knows it by. */
export const unitFromAnswer = ({
	level,
	number,
	name,
}: {
	level: number;
	number: number;
	name: string;
}): IUnitReading => ({ level, id: number, name });

/** The units the admin confirmed, as a change sends them back. */
export const unitsAsSent = (units: readonly IUnitKey[]) =>
	units.map(({ level, id }) => ({ level, number: id }));

// Write-back is stored under these two words, and the blocks beside the levels are still asked for by them.
const writeBackScopeOf = (level: number) =>
	level === TEAM_LEVEL ? "Team" : "Portfolio";

export const readMappingReaders = async (
	connectionId: number,
	level: number,
	type: string,
): Promise<IUnitReading[]> =>
	(
		await askGraphQl(mappingReadersQuery, { connectionId, level, type })
	).mappingReaders.map(unitFromAnswer);

export const readItemTypeProposals = async (
	tracker: WorkTrackingSystemType,
): Promise<IProposedLevel[]> =>
	(
		await askGraphQl(itemTypeProposalsQuery, { tracker: trackerNamed(tracker) })
	).itemTypeProposals.map(({ level, types }) => ({ level, types: [...types] }));

export const addItemType = async (
	connectionId: number,
	level: number,
	type: string,
	version: string,
): Promise<void> => {
	const answered = await askGraphQl(addItemTypeMutation, {
		connectionId,
		level,
		type,
		version,
	});
	failWhenRefused(answered.addItemType.refusal);
};

export const removeItemType = async (
	connectionId: number,
	level: number,
	type: string,
	version: string,
	confirmedUnits: readonly IUnitKey[],
): Promise<void> => {
	const answered = await askGraphQl(removeItemTypeMutation, {
		connectionId,
		level,
		type,
		version,
		confirmedUnits: unitsAsSent(confirmedUnits),
	});
	failWhenRefused(answered.removeItemType.refusal);
};

export const setStartingTypes = async (
	connectionId: number,
	levels: readonly IProposedLevel[],
): Promise<void> => {
	const answered = await askGraphQl(setStartingTypesMutation, {
		connectionId,
		levels: levels.map(({ level, types }) => ({ level, types })),
	});
	failWhenRefused(answered.setStartingTypes.refusal);
};
