import { askGraphQl } from "../../services/Api/askGraphQl";
import { deleteConnection } from "./changes/deleteConnection";
import {
	connectionFromAnswer,
	type ListedConnection,
} from "./reads/connectionFromAnswer";
import { connectionsQuery } from "./reads/connectionsQuery";

export interface IConnectionsApi {
	/** Every connection, in the server's order. */
	getConnections(): Promise<ListedConnection[]>;
	/** Fails with a conflict and the server's sentence while a unit still uses the connection. */
	deleteConnection(connectionId: number): Promise<void>;
}

export class ConnectionsApi implements IConnectionsApi {
	async getConnections(): Promise<ListedConnection[]> {
		const { connections } = await askGraphQl(connectionsQuery, {});
		return connections.map(connectionFromAnswer);
	}

	deleteConnection(connectionId: number): Promise<void> {
		return deleteConnection(connectionId);
	}
}
