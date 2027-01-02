import type {
	IConnectionMapping,
	ILevelDefaults,
	IUnitKey,
	IUnitReading,
} from "../../models/Mapping/ConnectionMapping";
import type { IMappingCopyPreview } from "../../models/Mapping/MappingCopyPreview";
import type { IProposedLevel } from "../../models/Mapping/ProposedLevel";
import type { WorkTrackingSystemType } from "../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	addItemType,
	readItemTypeProposals,
	readMapping,
	readMappingReaders,
	removeItemType,
	setStartingTypes,
} from "./mappings/connectionMappingOperations";
import {
	copyMapping,
	readMappingCopyPreview,
} from "./mappings/copyMappingOperations";
import { saveLevelDefaults } from "./mappings/levelDefaultsOperations";

/** How each connection's item types are mapped onto the levels, what the units of a level follow, and a System Admin's changes to both. */
export interface IConnectionMappingApi {
	getMapping(connectionId: number): Promise<IConnectionMapping>;
	/** The units that tick `type` on the level with the number `level`. */
	getReaders(
		connectionId: number,
		level: number,
		type: string,
	): Promise<IUnitReading[]>;
	/** Adds `type` to the level; `version` is the one the mapping read answered. */
	addType(
		connectionId: number,
		level: number,
		type: string,
		version: string,
	): Promise<void>;
	/** Removes `type` from the level, naming the units the admin was shown as reading it. */
	removeType(
		connectionId: number,
		level: number,
		type: string,
		version: string,
		confirmedUnits: IUnitKey[],
	): Promise<void>;
	/** The types a new connection of the tracker starts with, one list for each level the tracker fills. */
	getProposals(tracker: WorkTrackingSystemType): Promise<IProposedLevel[]>;
	/** Stores the lists the admin chose for a new connection, once and only while nothing is stored for it. */
	setStartingTypes(
		connectionId: number,
		levels: IProposedLevel[],
	): Promise<void>;
	/**
	 * Stores the defaults of one level that `defaults` names; `version` is the defaults version the mapping read answered
	 * for the level, absent while nothing is stored for the level yet.
	 */
	saveLevelDefaults(
		connectionId: number,
		level: number,
		defaults: ILevelDefaults,
		version: string | undefined,
		startUpdates: boolean,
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

export class ConnectionMappingApi implements IConnectionMappingApi {
	getMapping(connectionId: number): Promise<IConnectionMapping> {
		return readMapping(connectionId);
	}

	getReaders(
		connectionId: number,
		level: number,
		type: string,
	): Promise<IUnitReading[]> {
		return readMappingReaders(connectionId, level, type);
	}

	addType(
		connectionId: number,
		level: number,
		type: string,
		version: string,
	): Promise<void> {
		return addItemType(connectionId, level, type, version);
	}

	removeType(
		connectionId: number,
		level: number,
		type: string,
		version: string,
		confirmedUnits: IUnitKey[],
	): Promise<void> {
		return removeItemType(connectionId, level, type, version, confirmedUnits);
	}

	getProposals(tracker: WorkTrackingSystemType): Promise<IProposedLevel[]> {
		return readItemTypeProposals(tracker);
	}

	setStartingTypes(
		connectionId: number,
		levels: IProposedLevel[],
	): Promise<void> {
		return setStartingTypes(connectionId, levels);
	}

	saveLevelDefaults(
		connectionId: number,
		level: number,
		defaults: ILevelDefaults,
		version: string | undefined,
		startUpdates: boolean,
	): Promise<void> {
		return saveLevelDefaults(
			connectionId,
			level,
			defaults,
			version,
			startUpdates,
		);
	}

	getCopyPreview(
		targetConnectionId: number,
		sourceConnectionId: number,
	): Promise<IMappingCopyPreview> {
		return readMappingCopyPreview(targetConnectionId, sourceConnectionId);
	}

	copyMapping(
		targetConnectionId: number,
		sourceConnectionId: number,
		targetVersion: string,
		sourceVersion: string,
		confirmedUnits: IUnitKey[],
	): Promise<void> {
		return copyMapping(
			targetConnectionId,
			sourceConnectionId,
			targetVersion,
			sourceVersion,
			confirmedUnits,
		);
	}
}
