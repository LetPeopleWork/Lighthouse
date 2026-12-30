import type { IWorkTrackingSystemConnection } from "./WorkTrackingSystemConnection";

/** What a new connection to a tracker starts with and what has to be entered for it. */
export type TrackerTemplate = Pick<
	IWorkTrackingSystemConnection,
	| "name"
	| "workTrackingSystem"
	| "options"
	| "availableAuthenticationMethods"
	| "highestFillablePlace"
>;

/** The trackers a connection can be made to, as far as they can truthfully be told. */
export type TrackersState =
	| { status: "loading" }
	| { status: "failed"; askAgain: () => void }
	| { status: "ready"; trackers: TrackerTemplate[] };
