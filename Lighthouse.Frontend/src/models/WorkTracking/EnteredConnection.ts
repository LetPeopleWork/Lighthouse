import type { IWorkTrackingSystemConnection } from "./WorkTrackingSystemConnection";

/** What the forms hold of a connection. A new one has no id yet, and a stored one names the version it was filled from. */
export type EnteredConnection = Pick<
	IWorkTrackingSystemConnection,
	| "id"
	| "name"
	| "workTrackingSystem"
	| "authenticationMethodKey"
	| "options"
	| "concurrencyToken"
>;

/** A stored connection and the version the next change to it has to name. */
export type SavedConnection = Pick<
	IWorkTrackingSystemConnection,
	"id" | "concurrencyToken"
>;
