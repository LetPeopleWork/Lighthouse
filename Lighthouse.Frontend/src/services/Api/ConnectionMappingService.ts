import type { IUnitKey } from "../../models/Mapping/ConnectionMapping";
import {
	type IMappingCopyPreview,
	MappingCopyPreviewSchema,
} from "../../models/Mapping/MappingCopyPreview";
import { BaseApiService } from "./BaseApiService";

/** Copies the item types of one connection onto another one of the same kind of tracker. */
export interface IConnectionMappingService {
	/** What copying the source connection's mapping onto the target would change. */
	getCopyPreview(
		targetConnectionId: number,
		sourceConnectionId: number,
	): Promise<IMappingCopyPreview>;
	/** Copies the source's mapping onto the target, naming the units the preview said stop reading a type. */
	copyMapping(
		targetConnectionId: number,
		sourceConnectionId: number,
		targetVersion: string,
		sourceVersion: string,
		confirmedUnits: IUnitKey[],
	): Promise<void>;
}

export class ConnectionMappingService
	extends BaseApiService
	implements IConnectionMappingService
{
	public getCopyPreview(
		targetConnectionId: number,
		sourceConnectionId: number,
	): Promise<IMappingCopyPreview> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`/connection-mappings/${targetConnectionId}/copy-preview`,
				{ params: { from: sourceConnectionId } },
			);
			return BaseApiService.parse(MappingCopyPreviewSchema, response.data);
		});
	}

	public copyMapping(
		targetConnectionId: number,
		sourceConnectionId: number,
		targetVersion: string,
		sourceVersion: string,
		confirmedUnits: IUnitKey[],
	): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post(
				`/connection-mappings/${targetConnectionId}/copies`,
				{
					from: sourceConnectionId,
					targetVersion,
					sourceVersion,
					confirmedUnits,
				},
			);
		});
	}
}
