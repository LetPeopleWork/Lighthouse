import type { IConnectionValidationResult } from "../../models/WorkTracking/ConnectionValidationResult";
import type {
	EnteredConnection,
	SavedConnection,
} from "../../models/WorkTracking/EnteredConnection";
import type { TrackerTemplate } from "../../models/WorkTracking/TrackerTemplate";
import { ApiError } from "../../services/Api/ApiError";
import { askGraphQl } from "../../services/Api/askGraphQl";
import { checkConnection } from "./changes/checkConnection";
import { deleteConnection } from "./changes/deleteConnection";
import { saveConnection } from "./changes/saveConnection";
import {
	connectionFromAnswer,
	type ListedConnection,
	type StoredConnection,
	storedConnectionFromAnswer,
	trackerFromAnswer,
} from "./reads/connectionFromAnswer";
import { connectionQuery } from "./reads/connectionQuery";
import { connectionsQuery } from "./reads/connectionsQuery";
import { trackersQuery } from "./reads/trackersQuery";

const NOT_FOUND = 404;

export interface IConnectionsApi {
	/** Every connection, in the server's order. */
	getConnections(): Promise<ListedConnection[]>;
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
}

export class ConnectionsApi implements IConnectionsApi {
	async getConnections(): Promise<ListedConnection[]> {
		const { connections } = await askGraphQl(connectionsQuery, {});
		return connections.map(connectionFromAnswer);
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
}
