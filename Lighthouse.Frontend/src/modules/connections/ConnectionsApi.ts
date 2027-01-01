import type { IBoard } from "../../models/Boards/Board";
import type { IBoardInformation } from "../../models/Boards/BoardInformation";
import type { IConnectionHealth } from "../../models/WorkTracking/ConnectionHealth";
import type { IConnectionValidationResult } from "../../models/WorkTracking/ConnectionValidationResult";
import type {
	EnteredConnection,
	SavedConnection,
} from "../../models/WorkTracking/EnteredConnection";
import type { TrackerTemplate } from "../../models/WorkTracking/TrackerTemplate";
import type {
	IConnectionAdditionalFields,
	IConnectionWriteBackMappings,
	ISaveAdditionalFields,
	ISaveWriteBackMappings,
	IWorkTrackingSystemConnection,
} from "../../models/WorkTracking/WorkTrackingSystemConnection";
import type { WriteBackAppliesTo } from "../../models/WorkTracking/WriteBackMappingDefinition";
import { ApiError } from "../../services/Api/ApiError";
import { askGraphQl } from "../../services/Api/askGraphQl";
import { readBoard, readBoards } from "./boards/boardsQuery";
import { checkConnection } from "./changes/checkConnection";
import { deleteConnection } from "./changes/deleteConnection";
import { saveConnection } from "./changes/saveConnection";
import {
	readAdditionalFields,
	saveAdditionalFields,
} from "./fields/additionalFieldsOperations";
import {
	addAllowedCardFolder,
	readAllowedCardFolders,
	removeAllowedCardFolder,
} from "./folders/allowedCardFoldersOperations";
import {
	readConnectionHealth,
	testConnection,
} from "./health/connectionHealthOperations";
import {
	readWriteBackMappings,
	saveWriteBackMappings,
} from "./mappings/writeBackMappingsOperations";
import { connectionChoicesQuery } from "./reads/connectionChoicesQuery";
import {
	choiceFromAnswer,
	connectionFromAnswer,
	type ListedConnection,
	type StoredConnection,
	storedConnectionFromAnswer,
	trackerFromAnswer,
} from "./reads/connectionFromAnswer";
import { connectionQuery } from "./reads/connectionQuery";
import { connectionsQuery } from "./reads/connectionsQuery";
import { trackersQuery } from "./reads/trackersQuery";
import { endSignIn, startSignIn } from "./sign-in/signInOperations";

const NOT_FOUND = 404;

export interface IConnectionsApi {
	/** Every connection, in the server's order. */
	getConnections(): Promise<ListedConnection[]>;
	/** The connections a unit chooses from, which someone who only administers a unit may read. */
	getConnectionChoices(): Promise<IWorkTrackingSystemConnection[]>;
	/** Asks the tracker. Fails with the sentence of the server when there are no boards to give. */
	getBoards(connectionId: number): Promise<IBoard[]>;
	getBoard(connectionId: number, boardId: string): Promise<IBoardInformation>;
	/** What a new connection to each supported tracker starts with. */
	getTrackers(): Promise<TrackerTemplate[]>;
	/** Null when no such connection exists. */
	getConnection(connectionId: number): Promise<StoredConnection | null>;
	/** Asks the tracker whether it accepts what was entered. Saves nothing. */
	checkConnection(
		connection: EnteredConnection,
	): Promise<IConnectionValidationResult>;
	/** Creates a connection without an id and changes one that has one. */
	saveConnection(connection: EnteredConnection): Promise<SavedConnection>;
	/** Fails with a conflict and the server's sentence while a unit still uses the connection. */
	deleteConnection(connectionId: number): Promise<void>;
	getAdditionalFields(
		connectionId: number,
	): Promise<IConnectionAdditionalFields>;
	/** Takes the whole wanted list; fails when nothing was stored. */
	saveAdditionalFields(
		connectionId: number,
		save: ISaveAdditionalFields,
	): Promise<IConnectionAdditionalFields>;
	getWriteBackMappings(
		connectionId: number,
	): Promise<IConnectionWriteBackMappings>;
	/** Takes the wanted list of one level and answers the mappings of all; fails when nothing was stored. */
	saveWriteBackMappings(
		connectionId: number,
		appliesTo: WriteBackAppliesTo,
		save: ISaveWriteBackMappings,
	): Promise<IConnectionWriteBackMappings>;
	/** Fails when the health cannot be read, so that a failure cannot be taken for an empty list. */
	getConnectionHealth(): Promise<IConnectionHealth[]>;
	/** Asks the tracker and answers the new verdict. */
	testConnection(connectionId: number): Promise<IConnectionHealth>;
	/** The address at the provider to open. */
	startSignIn(connectionId: number): Promise<string>;
	endSignIn(connectionId: number): Promise<void>;
	/** The folders Lighthouse may read, each with everything below it. */
	getAllowedCardFolders(): Promise<string[]>;
	/** Answers the list afterwards. Fails with the server's sentence when the folder is refused. */
	addAllowedCardFolder(folder: string): Promise<string[]>;
	/** Answers the list afterwards. */
	removeAllowedCardFolder(folder: string): Promise<string[]>;
}

export class ConnectionsApi implements IConnectionsApi {
	async getConnections(): Promise<ListedConnection[]> {
		const { connections } = await askGraphQl(connectionsQuery, {});
		return connections.map(connectionFromAnswer);
	}

	async getConnectionChoices(): Promise<IWorkTrackingSystemConnection[]> {
		const { connectionChoices } = await askGraphQl(connectionChoicesQuery, {});
		return connectionChoices.map(choiceFromAnswer);
	}

	getBoards(connectionId: number): Promise<IBoard[]> {
		return readBoards(connectionId);
	}

	getBoard(connectionId: number, boardId: string): Promise<IBoardInformation> {
		return readBoard(connectionId, boardId);
	}

	async getTrackers(): Promise<TrackerTemplate[]> {
		const { trackers } = await askGraphQl(trackersQuery, {});
		return trackers.map(trackerFromAnswer);
	}

	async getConnection(connectionId: number): Promise<StoredConnection | null> {
		try {
			const { connection } = await askGraphQl(connectionQuery, {
				id: connectionId,
			});
			return connection && storedConnectionFromAnswer(connection);
		} catch (error) {
			if (error instanceof ApiError && error.code === NOT_FOUND) {
				return null;
			}
			throw error;
		}
	}

	checkConnection(
		connection: EnteredConnection,
	): Promise<IConnectionValidationResult> {
		return checkConnection(connection);
	}

	saveConnection(connection: EnteredConnection): Promise<SavedConnection> {
		return saveConnection(connection);
	}

	deleteConnection(connectionId: number): Promise<void> {
		return deleteConnection(connectionId);
	}

	getAdditionalFields(
		connectionId: number,
	): Promise<IConnectionAdditionalFields> {
		return readAdditionalFields(connectionId);
	}

	saveAdditionalFields(
		connectionId: number,
		save: ISaveAdditionalFields,
	): Promise<IConnectionAdditionalFields> {
		return saveAdditionalFields(connectionId, save);
	}

	getWriteBackMappings(
		connectionId: number,
	): Promise<IConnectionWriteBackMappings> {
		return readWriteBackMappings(connectionId);
	}

	saveWriteBackMappings(
		connectionId: number,
		appliesTo: WriteBackAppliesTo,
		save: ISaveWriteBackMappings,
	): Promise<IConnectionWriteBackMappings> {
		return saveWriteBackMappings(connectionId, appliesTo, save);
	}

	getConnectionHealth(): Promise<IConnectionHealth[]> {
		return readConnectionHealth();
	}

	testConnection(connectionId: number): Promise<IConnectionHealth> {
		return testConnection(connectionId);
	}

	startSignIn(connectionId: number): Promise<string> {
		return startSignIn(connectionId);
	}

	endSignIn(connectionId: number): Promise<void> {
		return endSignIn(connectionId);
	}

	getAllowedCardFolders(): Promise<string[]> {
		return readAllowedCardFolders();
	}

	addAllowedCardFolder(folder: string): Promise<string[]> {
		return addAllowedCardFolder(folder);
	}

	removeAllowedCardFolder(folder: string): Promise<string[]> {
		return removeAllowedCardFolder(folder);
	}
}
