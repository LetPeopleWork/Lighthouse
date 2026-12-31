import { z } from "zod";
import {
	ConnectionDefaultNames,
	type EstimationDefaultName,
	type FieldDefaultName,
	type IWorkTrackingSystemConnection,
	isConnectionDefaultName,
	isEstimationDefaultName,
	WorkTrackingSystemConnection,
} from "../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IWriteBackMappingDefinition,
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../models/WorkTracking/WriteBackMappingDefinition";
import { BaseApiService } from "./BaseApiService";

const FieldDefaultSchema = z.number().nullable().optional();

const EstimationDefaultSchema = z
	.object({
		additionalFieldDefinitionId: z
			.number()
			.nullish()
			.transform((id) => id ?? null),
		unit: z
			.string()
			.nullish()
			.transform((unit) => unit ?? null),
		useNonNumericEstimation: z
			.boolean()
			.nullish()
			.transform((nonNumeric) => nonNumeric ?? false),
		estimationCategoryValues: z
			.array(z.string())
			.nullish()
			.transform((values) => values ?? []),
	})
	.nullable()
	.optional();

const ParentSourcesDefaultSchema = z
	.array(
		z.object({
			kind: z.enum(["TrackerParent", "AdditionalField"]),
			additionalFieldDefinitionId: z.number().nullish(),
		}),
	)
	.nullable()
	.optional();

const ConnectionDefaultsSchema = z.object({
	defaults: z
		.object({
			...(Object.fromEntries(
				ConnectionDefaultNames.map((name) => [
					name,
					isEstimationDefaultName(name)
						? EstimationDefaultSchema
						: FieldDefaultSchema,
				]),
			) as Record<FieldDefaultName, typeof FieldDefaultSchema> &
				Record<EstimationDefaultName, typeof EstimationDefaultSchema>),
			parentSourcesForTeams: ParentSourcesDefaultSchema,
			parentSourcesForPortfolios: ParentSourcesDefaultSchema,
		})
		.nullable()
		.optional(),
	supportedDefaults: z.array(z.string()).nullable().optional(),
});

export interface IWorkTrackingSystemService {
	getConfiguredWorkTrackingSystems(): Promise<IWorkTrackingSystemConnection[]>;
	getConnectionSummaries(): Promise<IWorkTrackingSystemConnection[]>;
}

export class WorkTrackingSystemService
	extends BaseApiService
	implements IWorkTrackingSystemService
{
	async getConfiguredWorkTrackingSystems(): Promise<
		IWorkTrackingSystemConnection[]
	> {
		return await this.withErrorHandling(async () => {
			const response = await this.apiService.get<
				IWorkTrackingSystemConnection[]
			>("/worktrackingsystemconnections");

			return BaseApiService.asArray(
				response.data,
				"/worktrackingsystemconnections",
			).map((connection) =>
				this.deserializeWorkTrackingSystemConnection(connection),
			);
		});
	}

	/**
	 * The connections as a Team or Portfolio Admin may read them: name, system, additional fields and
	 * defaults, without options, authentication or usage. Every role may call it, a System Admin included.
	 */
	async getConnectionSummaries(): Promise<IWorkTrackingSystemConnection[]> {
		return await this.withErrorHandling(async () => {
			const response = await this.apiService.get<
				IWorkTrackingSystemConnection[]
			>("/worktrackingsystemconnections/summary");

			return BaseApiService.asArray(
				response.data,
				"/worktrackingsystemconnections/summary",
			).map((connection) =>
				this.deserializeWorkTrackingSystemConnection(connection),
			);
		});
	}

	private deserializeWorkTrackingSystemConnection(
		workTrackingSystemConnection: IWorkTrackingSystemConnection,
	) {
		return new WorkTrackingSystemConnection({
			name: workTrackingSystemConnection.name,
			workTrackingSystem: workTrackingSystemConnection.workTrackingSystem,
			options: workTrackingSystemConnection.options ?? [],
			id: workTrackingSystemConnection.id,
			authenticationMethodKey:
				workTrackingSystemConnection.authenticationMethodKey,
			authenticationMethodDisplayName:
				workTrackingSystemConnection.authenticationMethodDisplayName,
			availableAuthenticationMethods:
				workTrackingSystemConnection.availableAuthenticationMethods,
			additionalFieldDefinitions:
				workTrackingSystemConnection.additionalFieldDefinitions ?? [],
			writeBackMappingDefinitions: (
				workTrackingSystemConnection.writeBackMappingDefinitions ?? []
			).map((m) =>
				this.deserializeWriteBackMapping(
					m as unknown as Record<string, unknown>,
				),
			),
			requiresReconnect: workTrackingSystemConnection.requiresReconnect,
			concurrencyToken: workTrackingSystemConnection.concurrencyToken,
			usedBy: workTrackingSystemConnection.usedBy,
			grantedRights: workTrackingSystemConnection.grantedRights,
			needsWriteConsent: workTrackingSystemConnection.needsWriteConsent,
			highestFillablePlace: workTrackingSystemConnection.highestFillablePlace,
			...this.deserializeDefaults(workTrackingSystemConnection),
		});
	}

	private deserializeDefaults(connection: IWorkTrackingSystemConnection) {
		const { defaults, supportedDefaults } = BaseApiService.parse(
			ConnectionDefaultsSchema,
			connection,
		);
		// A server newer than this page may offer a default the page has no row for yet.
		return {
			defaults: defaults ?? undefined,
			supportedDefaults: supportedDefaults?.filter(isConnectionDefaultName),
		};
	}

	private deserializeWriteBackMapping(
		raw: Record<string, unknown>,
	): IWriteBackMappingDefinition {
		const valueSource = raw.valueSource;
		const appliesTo = raw.appliesTo;
		const targetValueType = raw.targetValueType;

		return {
			id: raw.id as number,
			additionalFieldDefinitionId:
				(raw.additionalFieldDefinitionId as number | null) ?? null,
			dateFormat: (raw.dateFormat as string | null) ?? null,
			valueSource:
				typeof valueSource === "string"
					? (WriteBackValueSource[
							valueSource as keyof typeof WriteBackValueSource
						] as unknown as WriteBackValueSource)
					: (valueSource as WriteBackValueSource),
			appliesTo:
				typeof appliesTo === "string"
					? (WriteBackAppliesTo[
							appliesTo as keyof typeof WriteBackAppliesTo
						] as unknown as WriteBackAppliesTo)
					: (appliesTo as WriteBackAppliesTo),
			targetValueType:
				typeof targetValueType === "string"
					? (WriteBackTargetValueType[
							targetValueType as keyof typeof WriteBackTargetValueType
						] as unknown as WriteBackTargetValueType)
					: (targetValueType as WriteBackTargetValueType),
		};
	}
}
