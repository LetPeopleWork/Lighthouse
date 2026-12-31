import { graphql } from "../../../generated";
import type {
	ConnectionHealthState as AnsweredState,
	Tracker,
} from "../../../generated/graphql";
import type {
	ConnectionHealthState,
	IConnectionHealth,
} from "../../../models/WorkTracking/ConnectionHealth";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { typeOfTracker } from "../reads/connectionFromAnswer";

const connectionHealthQuery = graphql(`
	query ConnectionHealth {
		connectionHealth {
			connectionId
			connectionName
			tracker
			state
			message
			observedAt
		}
	}
`);

const testConnectionMutation = graphql(`
	mutation TestConnection($id: Int!) {
		testConnection(id: $id) {
			connectionId
			connectionName
			tracker
			state
			message
			observedAt
		}
	}
`);

const WORDS_OF_STATES: Record<AnsweredState, ConnectionHealthState> = {
	UNKNOWN: "Unknown",
	HEALTHY: "Healthy",
	UNREACHABLE: "Unreachable",
	AUTHENTICATION_FAILED: "AuthenticationFailed",
};

interface AnsweredHealth {
	connectionId: number;
	connectionName: string;
	tracker: Tracker;
	state: AnsweredState;
	message?: string | null;
	observedAt?: string | null;
}

const healthFromAnswer = ({
	tracker,
	state,
	connectionId,
	connectionName,
	message,
	observedAt,
}: AnsweredHealth): IConnectionHealth => ({
	connectionId,
	connectionName,
	workTrackingSystem: typeOfTracker(tracker),
	state: WORDS_OF_STATES[state],
	message,
	observedAt,
});

export const readConnectionHealth = async (): Promise<IConnectionHealth[]> =>
	(await askGraphQl(connectionHealthQuery, {})).connectionHealth.map(
		healthFromAnswer,
	);

export const testConnection = async (id: number): Promise<IConnectionHealth> =>
	healthFromAnswer(
		(await askGraphQl(testConnectionMutation, { id })).testConnection,
	);
