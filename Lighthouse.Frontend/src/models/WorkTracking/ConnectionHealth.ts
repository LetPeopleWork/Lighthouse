/**
 * What Lighthouse is willing to say about one connection's credential. `Unknown` is the state of a
 * connection nothing has been observed about, and it is deliberately not rendered as healthy:
 * claiming a credential works because nothing has disproved it is how a status icon comes to mislead.
 */
export type ConnectionHealthState =
	"Unknown" | "Healthy" | "Unreachable" | "AuthenticationFailed";

export interface IConnectionHealth {
	connectionId: number;
	connectionName: string;
	workTrackingSystem: string;
	state: ConnectionHealthState;
	/** The sentence an administrator reads. Written by the connector; absent while the state is `Unknown`. */
	message?: string | null;
	/** When the state was observed. Absent while the state is `Unknown`. */
	observedAt?: string | null;
}
