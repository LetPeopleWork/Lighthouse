import { graphql } from "../../../generated";
import type {
	WriteBackTargetValueType as SchemaTargetValueType,
	WriteBackValueSource as SchemaValueSource,
} from "../../../generated/graphql";
import type {
	IConnectionWriteBackMappings,
	ISaveWriteBackMappings,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IWriteBackMappingDefinition,
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { refusedSave } from "../changes/refusedSave";

const writeBackMappingsQuery = graphql(`
	query WriteBackMappingsOfConnection($id: Int!) {
		connection(id: $id) {
			id
			version
			writeBackMappings {
				id
				level
				valueSource
				additionalFieldId
				targetValueType
				dateFormat
			}
		}
	}
`);

const saveWriteBackMappingsMutation = graphql(`
	mutation SaveWriteBackMappings(
		$connectionId: Int!
		$level: Int!
		$edit: WriteBackMappingsEdit!
	) {
		saveWriteBackMappings(
			connectionId: $connectionId
			level: $level
			edit: $edit
		) {
			mappings {
				id
				level
				valueSource
				additionalFieldId
				targetValueType
				dateFormat
			}
			version
			refusal {
				reason
				message
			}
		}
	}
`);

const VALUE_SOURCES: Record<SchemaValueSource, WriteBackValueSource> = {
	WORK_ITEM_AGE_CYCLE_TIME: WriteBackValueSource.WorkItemAgeCycleTime,
	FEATURE_SIZE: WriteBackValueSource.FeatureSize,
	FORECAST_PERCENTILE50: WriteBackValueSource.ForecastPercentile50,
	FORECAST_PERCENTILE70: WriteBackValueSource.ForecastPercentile70,
	FORECAST_PERCENTILE85: WriteBackValueSource.ForecastPercentile85,
	FORECAST_PERCENTILE95: WriteBackValueSource.ForecastPercentile95,
	SLE_RISK: WriteBackValueSource.SleRisk,
	FORECASTED_START_PERCENTILE50:
		WriteBackValueSource.ForecastedStartPercentile50,
	FORECASTED_START_PERCENTILE70:
		WriteBackValueSource.ForecastedStartPercentile70,
	FORECASTED_START_PERCENTILE85:
		WriteBackValueSource.ForecastedStartPercentile85,
	FORECASTED_START_PERCENTILE95:
		WriteBackValueSource.ForecastedStartPercentile95,
};

const TARGET_VALUE_TYPES: Record<
	SchemaTargetValueType,
	WriteBackTargetValueType
> = {
	DATE: WriteBackTargetValueType.Date,
	FORMATTED_TEXT: WriteBackTargetValueType.FormattedText,
};

/** The number the schema names a level by. */
const NUMBER_OF_LEVEL: Record<WriteBackAppliesTo, number> = {
	[WriteBackAppliesTo.Team]: 1,
	[WriteBackAppliesTo.Portfolio]: 2,
};

const schemaNameOf = <TName extends string>(
	names: Record<TName, number>,
	value: number,
): TName => {
	const found = (Object.keys(names) as TName[]).find(
		(name) => names[name] === value,
	);
	// A page loaded before an upgrade can hold a value it has no name for. Leaving it out would let
	// the server fill in another one, so nothing is sent.
	if (found === undefined) {
		throw new Error(
			"This page cannot save a write-back mapping it does not recognise. Reload the page to pick up the current version, then try again.",
		);
	}
	return found;
};

interface AnsweredMapping {
	id: number;
	level: number;
	valueSource: SchemaValueSource;
	additionalFieldId: number | null;
	targetValueType: SchemaTargetValueType;
	dateFormat: string | null;
}

export const mappingFromAnswer = ({
	id,
	level,
	valueSource,
	additionalFieldId,
	targetValueType,
	dateFormat,
}: AnsweredMapping): IWriteBackMappingDefinition => ({
	id,
	appliesTo:
		level === NUMBER_OF_LEVEL[WriteBackAppliesTo.Team]
			? WriteBackAppliesTo.Team
			: WriteBackAppliesTo.Portfolio,
	valueSource: VALUE_SOURCES[valueSource],
	additionalFieldDefinitionId: additionalFieldId,
	targetValueType: TARGET_VALUE_TYPES[targetValueType],
	dateFormat,
});

export const readWriteBackMappings = async (
	connectionId: number,
): Promise<IConnectionWriteBackMappings> => {
	const { connection } = await askGraphQl(writeBackMappingsQuery, {
		id: connectionId,
	});
	if (connection === null) {
		throw new ApiError(404, "No such connection.");
	}
	return {
		mappings: connection.writeBackMappings.map(mappingFromAnswer),
		concurrencyToken: connection.version,
	};
};

export const saveWriteBackMappings = async (
	connectionId: number,
	appliesTo: WriteBackAppliesTo,
	{ mappings, concurrencyToken }: ISaveWriteBackMappings,
): Promise<IConnectionWriteBackMappings> => {
	const { saveWriteBackMappings: saved } = await askGraphQl(
		saveWriteBackMappingsMutation,
		{
			connectionId,
			level: NUMBER_OF_LEVEL[appliesTo],
			edit: {
				version: concurrencyToken,
				mappings: mappings.map((mapping) => ({
					// A mapping the server has not stored yet goes without an id.
					...(mapping.id > 0 && { id: mapping.id }),
					valueSource: schemaNameOf(VALUE_SOURCES, mapping.valueSource),
					additionalFieldId: mapping.additionalFieldDefinitionId,
					targetValueType: schemaNameOf(
						TARGET_VALUE_TYPES,
						mapping.targetValueType,
					),
					dateFormat: mapping.dateFormat ?? null,
				})),
			},
		},
	);
	if (saved.mappings === null || saved.version === null) {
		throw refusedSave(saved.refusal);
	}
	return {
		mappings: saved.mappings.map(mappingFromAnswer),
		concurrencyToken: saved.version,
	};
};
