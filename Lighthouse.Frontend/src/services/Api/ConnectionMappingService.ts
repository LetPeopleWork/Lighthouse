import type {
	IConnectionMapping,
	IUnitKey,
	IUnitReading,
} from "../../models/Mapping/ConnectionMapping";
import { BaseApiService } from "./BaseApiService";

/** How each connection's item types are mapped onto the levels, and the System Admin's changes to it. */
export interface IConnectionMappingService {
	getMapping(connectionId: number): Promise<IConnectionMapping>;
	/** The units that tick `type` on the level with the stored key `level` (Team, Portfolio). */
	getReaders(
		connectionId: number,
		level: string,
		type: string,
	): Promise<IUnitReading[]>;
	/** Adds `type` to the level; `version` is the one the mapping read answered. */
	addType(
		connectionId: number,
		level: string,
		type: string,
		version: string,
	): Promise<void>;
	/** Removes `type` from the level, naming the units the admin was shown as reading it. */
	removeType(
		connectionId: number,
		level: string,
		type: string,
		version: string,
		confirmedUnits: IUnitKey[],
	): Promise<void>;
}

const notBuilt = (): Promise<never> =>
	Promise.reject(new Error("The connection mapping is not built yet."));

export class ConnectionMappingService
	extends BaseApiService
	implements IConnectionMappingService
{
	public getMapping(): Promise<IConnectionMapping> {
		return notBuilt();
	}

	public getReaders(): Promise<IUnitReading[]> {
		return notBuilt();
	}

	public addType(): Promise<void> {
		return notBuilt();
	}

	public removeType(): Promise<void> {
		return notBuilt();
	}
}
