import { z } from "zod";
import {
	ConnectionMappingSchema,
	type IConnectionMapping,
	type IUnitKey,
	type IUnitReading,
	UnitReadingSchema,
} from "../../models/Mapping/ConnectionMapping";
import {
	type IMappingCopyPreview,
	MappingCopyPreviewSchema,
} from "../../models/Mapping/MappingCopyPreview";
import type { UnitLevel } from "../../models/Mapping/UnitLevel";
import { BaseApiService } from "./BaseApiService";

/** How each connection's item types are mapped onto the levels, and the System Admin's changes to it. */
export interface IConnectionMappingService {
	getMapping(connectionId: number): Promise<IConnectionMapping>;
	/** The units that tick `type` on the level with the number `level` (1, 2). */
	getReaders(
		connectionId: number,
		level: UnitLevel,
		type: string,
	): Promise<IUnitReading[]>;
	/** Adds `type` to the level; `version` is the one the mapping read answered. */
	addType(
		connectionId: number,
		level: UnitLevel,
		type: string,
		version: string,
	): Promise<void>;
	/** Removes `type` from the level, naming the units the admin was shown as reading it. */
	removeType(
		connectionId: number,
		level: UnitLevel,
		type: string,
		version: string,
		confirmedUnits: IUnitKey[],
	): Promise<void>;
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

const levelPath = (connectionId: number, level: UnitLevel) =>
	`/connection-mappings/${connectionId}/levels/${level}`;

export class ConnectionMappingService
	extends BaseApiService
	implements IConnectionMappingService
{
	public getMapping(connectionId: number): Promise<IConnectionMapping> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`/connection-mappings/${connectionId}`,
			);
			return BaseApiService.parse(ConnectionMappingSchema, response.data);
		});
	}

	public getReaders(
		connectionId: number,
		level: UnitLevel,
		type: string,
	): Promise<IUnitReading[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`${levelPath(connectionId, level)}/readers`,
				{ params: { type } },
			);
			return BaseApiService.parse(z.array(UnitReadingSchema), response.data);
		});
	}

	public addType(
		connectionId: number,
		level: UnitLevel,
		type: string,
		version: string,
	): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post(`${levelPath(connectionId, level)}/types`, {
				type,
				version,
			});
		});
	}

	public removeType(
		connectionId: number,
		level: UnitLevel,
		type: string,
		version: string,
		confirmedUnits: IUnitKey[],
	): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post(`${levelPath(connectionId, level)}/removals`, {
				type,
				version,
				confirmedUnits,
			});
		});
	}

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
