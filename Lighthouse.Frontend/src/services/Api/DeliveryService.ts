import { z } from "zod";
import { Delivery, type IDelivery } from "../../models/Delivery";
import {
	ArchivedDelivery,
	ArchivedDeliverySchema,
} from "../../models/Delivery/ArchivedDelivery";
import {
	type DeliveryMetricsHistory,
	parseDeliveryMetricsHistory,
} from "../../models/Delivery/DeliveryMetricsHistory";
import {
	DeliveryNote,
	type IDeliveryNote,
} from "../../models/Delivery/DeliveryNote";
import {
	DeliverySourceOptionSchema,
	DeliverySourcePreviewSchema,
	DeliverySourceSchema,
	type IDeliverySource,
	type IDeliverySourceOption,
	type IDeliverySourcePreview,
} from "../../models/Delivery/DeliverySource";
import type { Feature } from "../../models/Feature";
import {
	DeliverySelectionMode,
	type IWorkItemRuleCondition,
	type IWorkItemRuleSchema,
} from "../../models/WorkItemRules";
import { BaseApiService } from "./BaseApiService";

export interface IDeliveryCreateOptions {
	upperUnitId: number;
	name: string;
	date: Date;
	featureIds: number[];
	selectionMode?: DeliverySelectionMode;
	sourceKey?: string;
	sourceReference?: string;
	publishForecastToSource?: boolean;
	rules?: IWorkItemRuleCondition[];
	mode?: "and" | "or";
}

/**
 * Asking for manual selection is also how a Delivery stops following a source: the server drops the
 * binding and keeps whatever name, date and Features the source last gave it.
 */
export interface IDeliveryUpdateOptions {
	deliveryId: number;
	name: string;
	date: Date;
	featureIds: number[];
	selectionMode?: DeliverySelectionMode;
	sourceKey?: string;
	sourceReference?: string;
	publishForecastToSource?: boolean;
	rules?: IWorkItemRuleCondition[];
	mode?: "and" | "or";
	concurrencyToken?: string;
}

/**
 * An upper unit's Deliveries, with the retired ones kept apart from the ones still running. They
 * arrive separated rather than flagged because they are worked out from different things - the
 * running ones from the Features as they stand now, the retired ones from what was written down
 * when they closed.
 */
export interface IUpperUnitDeliveries {
	active: Delivery[];
	archived: ArchivedDelivery[];
}

const UpperUnitDeliveriesSchema = z.object({
	active: z.array(z.custom<IDelivery>()),
	archived: z.array(ArchivedDeliverySchema),
});

export interface IDeliveryService {
	getByUpperUnit(upperUnitId: number): Promise<IUpperUnitDeliveries>;
	create(options: IDeliveryCreateOptions): Promise<void>;
	update(options: IDeliveryUpdateOptions): Promise<void>;
	delete(deliveryId: number): Promise<void>;
	archive(deliveryId: number, concurrencyToken?: string): Promise<void>;
	unarchive(deliveryId: number, concurrencyToken?: string): Promise<void>;
	getRuleSchema(upperUnitId: number): Promise<IWorkItemRuleSchema>;
	validateRules(
		upperUnitId: number,
		rules: IWorkItemRuleCondition[],
		mode?: "and" | "or",
	): Promise<Feature[]>;
	getMetricsHistory(deliveryId: number): Promise<DeliveryMetricsHistory>;
	getNotes(deliveryId: number): Promise<DeliveryNote[]>;
	addNote(deliveryId: number, text: string): Promise<DeliveryNote>;
	updateNote(
		deliveryId: number,
		noteId: number,
		text: string,
	): Promise<DeliveryNote>;
	deleteNote(deliveryId: number, noteId: number): Promise<void>;
	/**
	 * Three answers that all look like "nothing" and none of which may be turned into another. An
	 * empty source list means this connection has nothing a date could be bound to, which is the
	 * ordinary case and the reason the tab stays hidden. A refusal on a source key means the key is
	 * unknown or the Release behind it is gone — somebody has to go and fix a setting. A preview
	 * that resolves with no Features means the Release exists and has nothing tagged against it yet.
	 * Collapsing the refusal into the empty list is the tempting one, and it silently tells a user
	 * their configuration is fine when it is not.
	 */
	getDeliverySources(upperUnitId: number): Promise<IDeliverySource[]>;
	getDeliverySourceOptions(
		upperUnitId: number,
		sourceKey: string,
	): Promise<IDeliverySourceOption[]>;
	previewDeliverySource(
		upperUnitId: number,
		sourceKey: string,
		sourceReference: string,
	): Promise<IDeliverySourcePreview>;
}

export class DeliveryService
	extends BaseApiService
	implements IDeliveryService
{
	getByUpperUnit(upperUnitId: number): Promise<IUpperUnitDeliveries> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`/deliveries/portfolio/${upperUnitId}`,
			);
			const parsed = BaseApiService.parse(
				UpperUnitDeliveriesSchema,
				response.data,
			);

			return {
				active: parsed.active.map((data) => Delivery.fromBackend(data)),
				archived: parsed.archived.map((data) =>
					ArchivedDelivery.fromParsed(data),
				),
			};
		});
	}

	create({
		upperUnitId,
		name,
		date,
		featureIds,
		selectionMode = DeliverySelectionMode.Manual,
		sourceKey,
		sourceReference,
		publishForecastToSource,
		rules,
		mode,
	}: IDeliveryCreateOptions): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post<void>(`/deliveries/portfolio/${upperUnitId}`, {
				name,
				date: date.toISOString(),
				featureIds,
				selectionMode,
				sourceKey,
				sourceReference,
				publishForecastToSource,
				rules,
				mode,
			});
		});
	}

	update({
		deliveryId,
		name,
		date,
		featureIds,
		selectionMode = DeliverySelectionMode.Manual,
		sourceKey,
		sourceReference,
		publishForecastToSource,
		rules,
		mode,
		concurrencyToken,
	}: IDeliveryUpdateOptions): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.put<void>(`/deliveries/${deliveryId}`, {
				name,
				date: date.toISOString(),
				featureIds,
				selectionMode,
				sourceKey,
				sourceReference,
				publishForecastToSource,
				rules,
				mode,
				concurrencyToken,
			});
		});
	}

	delete(deliveryId: number): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete<void>(`/deliveries/${deliveryId}`);
		});
	}

	archive(deliveryId: number, concurrencyToken?: string): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post<void>(`/deliveries/${deliveryId}/archive`, {
				concurrencyToken,
			});
		});
	}

	unarchive(deliveryId: number, concurrencyToken?: string): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post<void>(`/deliveries/${deliveryId}/unarchive`, {
				concurrencyToken,
			});
		});
	}

	getRuleSchema(upperUnitId: number): Promise<IWorkItemRuleSchema> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IWorkItemRuleSchema>(
				`/portfolios/${upperUnitId}/delivery-rules/schema`,
			);
			return response.data;
		});
	}

	validateRules(
		upperUnitId: number,
		rules: IWorkItemRuleCondition[],
		mode?: "and" | "or",
	): Promise<Feature[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<Feature[]>(
				`/portfolios/${upperUnitId}/delivery-rules/validate`,
				{
					portfolioId: upperUnitId,
					rules,
					mode,
				},
			);
			return response.data;
		});
	}

	getMetricsHistory(deliveryId: number): Promise<DeliveryMetricsHistory> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`/deliveries/${deliveryId}/metrics-history`,
			);
			return parseDeliveryMetricsHistory(response.data);
		});
	}

	getNotes(deliveryId: number): Promise<DeliveryNote[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IDeliveryNote[]>(
				`/deliveries/${deliveryId}/notes`,
			);
			return response.data.map((note) => DeliveryNote.fromBackend(note));
		});
	}

	addNote(deliveryId: number, text: string): Promise<DeliveryNote> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<IDeliveryNote>(
				`/deliveries/${deliveryId}/notes`,
				{ text },
			);
			return DeliveryNote.fromBackend(response.data);
		});
	}

	updateNote(
		deliveryId: number,
		noteId: number,
		text: string,
	): Promise<DeliveryNote> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.put<IDeliveryNote>(
				`/deliveries/${deliveryId}/notes/${noteId}`,
				{ text },
			);
			return DeliveryNote.fromBackend(response.data);
		});
	}

	deleteNote(deliveryId: number, noteId: number): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete(`/deliveries/${deliveryId}/notes/${noteId}`);
		});
	}

	getDeliverySources(upperUnitId: number): Promise<IDeliverySource[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`/portfolios/${upperUnitId}/delivery-sources`,
			);
			return BaseApiService.parse(z.array(DeliverySourceSchema), response.data);
		});
	}

	getDeliverySourceOptions(
		upperUnitId: number,
		sourceKey: string,
	): Promise<IDeliverySourceOption[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`/portfolios/${upperUnitId}/delivery-sources/${sourceKey}/options`,
			);
			return BaseApiService.parse(
				z.array(DeliverySourceOptionSchema),
				response.data,
			);
		});
	}

	previewDeliverySource(
		upperUnitId: number,
		sourceKey: string,
		sourceReference: string,
	): Promise<IDeliverySourcePreview> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<unknown>(
				`/portfolios/${upperUnitId}/delivery-sources/${sourceKey}/preview`,
				{ sourceReference },
			);
			return BaseApiService.parse(DeliverySourcePreviewSchema, response.data);
		});
	}
}
