import { z } from "zod";
import type { IAdditionalFieldDefinition } from "../../models/WorkTracking/AdditionalFieldDefinition";
import {
	type IConnectionValidationPayload,
	type IConnectionValidationResult,
	readConnectionValidation,
} from "../../models/WorkTracking/ConnectionValidationResult";
import {
	ConnectionDefaultNames,
	type EstimationDefaultName,
	type FieldDefaultName,
	type IConnectionWriteBackMappings,
	type ISaveWriteBackMappings,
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

export interface IConnectionAdditionalFields {
	fields: IAdditionalFieldDefinition[];
	concurrencyToken: string;
}

export interface ISaveAdditionalFields extends IConnectionAdditionalFields {
	startUpdates: boolean;
}

export interface IWorkTrackingSystemService {
	getAdditionalFields(
		connectionId: number,
	): Promise<IConnectionAdditionalFields>;
	saveAdditionalFields(
		connectionId: number,
		save: ISaveAdditionalFields,
	): Promise<IConnectionAdditionalFields>;
	getWorkTrackingSystems(): Promise<IWorkTrackingSystemConnection[]>;
	getConfiguredWorkTrackingSystems(): Promise<IWorkTrackingSystemConnection[]>;
	getConnectionSummaries(): Promise<IWorkTrackingSystemConnection[]>;
	addNewWorkTrackingSystemConnection(
		newWorkTrackingSystemConnection: IWorkTrackingSystemConnection,
	): Promise<IWorkTrackingSystemConnection>;
	updateWorkTrackingSystemConnection(
		modifiedConnection: IWorkTrackingSystemConnection,
	): Promise<IWorkTrackingSystemConnection>;
	getWriteBackMappings(
		connectionId: number,
	): Promise<IConnectionWriteBackMappings>;
	saveWriteBackMappings(
		connectionId: number,
		appliesTo: WriteBackAppliesTo,
		save: ISaveWriteBackMappings,
	): Promise<IConnectionWriteBackMappings>;
	deleteWorkTrackingSystemConnection(connectionId: number): Promise<void>;
	validateWorkTrackingSystemConnection(
		workTrackingConnection: IWorkTrackingSystemConnection,
	): Promise<IConnectionValidationResult>;
}

const additionalFieldsRoute = (connectionId: number): string =>
	`/worktrackingsystemconnections/${connectionId}/additional-fields`;

const writeBackMappingsRoute = (connectionId: number) =>
	`/worktrackingsystemconnections/${connectionId}/write-back-mappings`;

export class WorkTrackingSystemService
	extends BaseApiService
	implements IWorkTrackingSystemService
{
	async getWorkTrackingSystems(): Promise<IWorkTrackingSystemConnection[]> {
		return await this.withErrorHandling(async () => {
			const response = await this.apiService.get<
				IWorkTrackingSystemConnection[]
			>("/worktrackingsystemconnections/supported");

			return BaseApiService.asArray(
				response.data,
				"/worktrackingsystemconnections/supported",
			).map((connection) =>
				this.deserializeWorkTrackingSystemConnection(connection),
			);
		});
	}

	validateWorkTrackingSystemConnection(
		workTrackingConnection: IWorkTrackingSystemConnection,
	): Promise<IConnectionValidationResult> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<
				boolean | IConnectionValidationPayload
			>(
				"/worktrackingsystemconnections/validate",
				this.serializeConnectionForApi(workTrackingConnection),
			);

			return readConnectionValidation(response.data);
		});
	}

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

	getAdditionalFields(
		connectionId: number,
	): Promise<IConnectionAdditionalFields> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IConnectionAdditionalFields>(
				additionalFieldsRoute(connectionId),
			);

			return response.data;
		});
	}

	saveAdditionalFields(
		connectionId: number,
		save: ISaveAdditionalFields,
	): Promise<IConnectionAdditionalFields> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.put<IConnectionAdditionalFields>(
				additionalFieldsRoute(connectionId),
				save,
			);

			return response.data;
		});
	}

	getWriteBackMappings(
		connectionId: number,
	): Promise<IConnectionWriteBackMappings> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IConnectionWriteBackMappings>(
				writeBackMappingsRoute(connectionId),
			);

			return this.deserializeWriteBackMappings(response.data);
		});
	}

	saveWriteBackMappings(
		connectionId: number,
		appliesTo: WriteBackAppliesTo,
		save: ISaveWriteBackMappings,
	): Promise<IConnectionWriteBackMappings> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.put<IConnectionWriteBackMappings>(
				`${writeBackMappingsRoute(connectionId)}/${WriteBackAppliesTo[appliesTo]}`,
				{
					concurrencyToken: save.concurrencyToken,
					// The route names the level, so no entry carries one.
					mappings: save.mappings.map(({ appliesTo: _, ...mapping }) => ({
						...mapping,
						valueSource: this.nameOfValueSource(mapping.valueSource),
						targetValueType: WriteBackTargetValueType[mapping.targetValueType],
					})),
				},
			);

			return this.deserializeWriteBackMappings(response.data);
		});
	}

	private deserializeWriteBackMappings(
		answer: IConnectionWriteBackMappings,
	): IConnectionWriteBackMappings {
		return {
			concurrencyToken: answer.concurrencyToken,
			mappings: answer.mappings.map((mapping) =>
				this.deserializeWriteBackMapping(
					mapping as unknown as Record<string, unknown>,
				),
			),
		};
	}

	async addNewWorkTrackingSystemConnection(
		newWorkTrackingSystemConnection: IWorkTrackingSystemConnection,
	): Promise<IWorkTrackingSystemConnection> {
		return await this.withErrorHandling(async () => {
			const response =
				await this.apiService.post<IWorkTrackingSystemConnection>(
					"/worktrackingsystemconnections",
					this.serializeConnectionForApi(newWorkTrackingSystemConnection),
				);

			return this.deserializeWorkTrackingSystemConnection(response.data);
		});
	}

	async updateWorkTrackingSystemConnection(
		modifiedConnection: IWorkTrackingSystemConnection,
	): Promise<IWorkTrackingSystemConnection> {
		// Both lists are left out so that this save keeps what is stored: each is saved on its own.
		const {
			additionalFieldDefinitions: _,
			writeBackMappingDefinitions: __,
			...connection
		} = this.serializeConnectionForApi({
			...modifiedConnection,
			writeBackMappingDefinitions: undefined,
		});
		return await this.withErrorHandling(async () => {
			const response = await this.apiService.put<IWorkTrackingSystemConnection>(
				`/worktrackingsystemconnections/${modifiedConnection.id}`,
				connection,
			);

			return this.deserializeWorkTrackingSystemConnection(response.data);
		});
	}

	deleteWorkTrackingSystemConnection(connectionId: number): Promise<void> {
		this.withErrorHandling(async () => {
			await this.apiService.delete(
				`/worktrackingsystemconnections/${connectionId}`,
			);
		}).catch((error: unknown) => {
			console.error("Error deleting the connection:", error);
		});
		return Promise.resolve();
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

	private serializeConnectionForApi(connection: IWorkTrackingSystemConnection) {
		return {
			...connection,
			writeBackMappingDefinitions: connection.writeBackMappingDefinitions?.map(
				(m) => ({
					...m,
					valueSource: this.nameOfValueSource(m.valueSource),
					appliesTo: WriteBackAppliesTo[m.appliesTo],
					targetValueType: WriteBackTargetValueType[m.targetValueType],
				}),
			),
		};
	}

	/**
	 * The wire carries the member name, so a source this build does not know has no name to send. That
	 * happens when the page was loaded from a bundle older than the server - a long-lived tab across an
	 * upgrade is enough.
	 *
	 * Refusing to save is the point. The name would otherwise be sent as undefined, which JSON drops,
	 * which the server reads as the first member of the enum: a field set up to receive a forecasted
	 * start date would silently begin receiving work item age, from an edit the admin made to something
	 * else entirely on the same screen.
	 */
	private nameOfValueSource(valueSource: WriteBackValueSource): string {
		const name = WriteBackValueSource[valueSource];

		if (name === undefined) {
			throw new Error(
				"This page cannot save a write-back mapping it does not recognise. Reload the page to pick up the current version, then try again.",
			);
		}

		return name;
	}
}
