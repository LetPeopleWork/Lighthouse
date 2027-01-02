import { graphql } from "../../../generated";
import type {
	ConnectionMappingQuery,
	LevelDefaultsEdit,
	SharedSetting,
} from "../../../generated/graphql";
import type { ILevelDefaults } from "../../../models/Mapping/ConnectionMapping";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import {
	estimationFromAnswer,
	parentSourcesFromAnswer,
} from "../../../services/Api/connectionAnswers";
import { failWhenRefused } from "../refusedChange";

const saveLevelDefaultsMutation = graphql(`
	mutation SaveLevelDefaults($connectionId: Int!, $level: Int!, $edit: LevelDefaultsEdit!) {
		saveLevelDefaults(connectionId: $connectionId, level: $level, edit: $edit) {
			refusal {
				reason
				message
			}
		}
	}
`);

type AnsweredLevel =
	ConnectionMappingQuery["connectionMapping"]["levels"][number];

/** Only the settings the level offers, since a page shows a row for each one it is given. */
export const defaultsFromAnswer = ({
	offeredDefaults,
	defaults,
}: Pick<AnsweredLevel, "offeredDefaults" | "defaults">):
	| ILevelDefaults
	| undefined => {
	if (!defaults) {
		return undefined;
	}
	const settings: Record<SharedSetting, ILevelDefaults> = {
		PARENT_SOURCES: {
			parentSources: parentSourcesFromAnswer(defaults.parentSources),
		},
		ESTIMATION: { estimation: estimationFromAnswer(defaults.estimation) },
		DEPENDENCY_FIELD: { dependencyField: defaults.dependencyField },
		SIZE_ESTIMATE_FIELD: { sizeEstimateField: defaults.sizeEstimateField },
		FEATURE_OWNER_FIELD: { featureOwnerField: defaults.featureOwnerField },
	};
	return offeredDefaults.reduce<ILevelDefaults>(
		(offered, setting) => Object.assign(offered, settings[setting]),
		{},
	);
};

const parentSourcesToSend = (
	sources: ILevelDefaults["parentSources"],
): LevelDefaultsEdit["parentSources"] =>
	sources?.map(({ kind, additionalFieldDefinitionId }) =>
		kind === "TrackerParent"
			? { kind: "TRACKER_PARENT" }
			: {
					kind: "ADDITIONAL_FIELD",
					additionalFieldId: additionalFieldDefinitionId,
				},
	) ?? null;

// Without a field nothing is estimated, whatever the other parts say.
const estimationToSend = (
	estimation: ILevelDefaults["estimation"],
): LevelDefaultsEdit["estimation"] =>
	estimation?.additionalFieldDefinitionId == null
		? null
		: {
				additionalFieldId: estimation.additionalFieldDefinitionId,
				unit: estimation.unit,
				useNonNumericEstimation: estimation.useNonNumericEstimation ?? false,
				estimationCategoryValues: estimation.estimationCategoryValues ?? [],
			};

/** Sends only the settings `edited` carries: one that is left out is kept, and one sent as null is cleared. */
export const saveLevelDefaults = async (
	connectionId: number,
	level: number,
	{ parentSources, estimation, ...fields }: ILevelDefaults,
	version: string | undefined,
	startUpdates: boolean,
): Promise<void> => {
	const answered = await askGraphQl(saveLevelDefaultsMutation, {
		connectionId,
		level,
		edit: {
			...fields,
			...(parentSources !== undefined && {
				parentSources: parentSourcesToSend(parentSources),
			}),
			...(estimation !== undefined && {
				estimation: estimationToSend(estimation),
			}),
			version,
			startUpdates,
		},
	});
	failWhenRefused(answered.saveLevelDefaults.refusal);
};
