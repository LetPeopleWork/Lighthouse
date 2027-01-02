import { graphql } from "../../../generated";
import type { IUnitKey } from "../../../models/Mapping/ConnectionMapping";
import type { IMappingCopyPreview } from "../../../models/Mapping/MappingCopyPreview";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";
import { unitFromAnswer, unitsAsSent } from "./connectionMappingOperations";

const mappingCopyPreviewQuery = graphql(`
	query MappingCopyPreview($connectionId: Int!, $from: Int!) {
		mappingCopyPreview(connectionId: $connectionId, from: $from) {
			preview {
				targetConnectionId
				sourceConnectionId
				targetVersion
				sourceVersion
				levels {
					level
					unitCount
					types {
						name
						onBothLevels
					}
				}
				removed {
					level
					type
				}
				stopReading {
					level
					number
					name
					types
				}
				leftWithNone {
					level
					number
					name
				}
				alreadyTheSame
			}
			refusal {
				reason
				message
			}
		}
	}
`);

const copyMappingMutation = graphql(`
	mutation CopyMapping($connectionId: Int!, $from: Int!, $targetVersion: String!, $sourceVersion: String!, $confirmedUnits: [UnitKey!]!) {
		copyMapping(connectionId: $connectionId, from: $from, targetVersion: $targetVersion, sourceVersion: $sourceVersion, confirmedUnits: $confirmedUnits) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readMappingCopyPreview = async (
	targetConnectionId: number,
	sourceConnectionId: number,
): Promise<IMappingCopyPreview> => {
	const {
		mappingCopyPreview: { preview, refusal },
	} = await askGraphQl(mappingCopyPreviewQuery, {
		connectionId: targetConnectionId,
		from: sourceConnectionId,
	});
	failWhenRefused(refusal);
	if (!preview) {
		throw new Error("The copy preview was answered without a preview.");
	}

	return {
		...preview,
		levels: preview.levels.map(({ level, unitCount, types }) => ({
			level,
			unitCount,
			types: types.map((type) => ({ ...type })),
		})),
		removed: preview.removed.map((removed) => ({ ...removed })),
		stopReading: preview.stopReading.map(({ types, ...unit }) => ({
			...unitFromAnswer(unit),
			types: [...types],
		})),
		leftWithNone: preview.leftWithNone.map(unitFromAnswer),
	};
};

export const copyMapping = async (
	targetConnectionId: number,
	sourceConnectionId: number,
	targetVersion: string,
	sourceVersion: string,
	confirmedUnits: readonly IUnitKey[],
): Promise<void> => {
	const answered = await askGraphQl(copyMappingMutation, {
		connectionId: targetConnectionId,
		from: sourceConnectionId,
		targetVersion,
		sourceVersion,
		confirmedUnits: unitsAsSent(confirmedUnits),
	});
	failWhenRefused(answered.copyMapping.refusal);
};
