import { PLACE_RIGHT_ABOVE_THE_LEAF_UNITS } from "../Levels/Level";
/** The two answers a person can give. Withdrawal is a separate act, not a third button. */
export type UsageDataDecisionValue = "granted" | "declined";

/**
 * What the server says about this instance and this browser.
 *
 * `decision` is null for a browser that has not answered - and also for one presenting a token this
 * instance never minted. The two are indistinguishable on purpose: an endpoint that told them apart
 * would let anyone find out whether a given token is real.
 */
export interface IUsageDataState {
	sending: boolean;
	decision: string | null;
	/**
	 * Whether whoever runs this instance has stopped usage data for everybody on it.
	 *
	 * The only field here that is about the instance rather than about this browser, and the reason
	 * the footer can say who stopped it. Without it, somebody who agreed and was then overruled is
	 * shown exactly what somebody who refused is shown, and reads it as their own doing.
	 */
	administratorDisabled: boolean;
	/**
	 * Whether to put the question to this browser now, unprompted.
	 *
	 * Worked out entirely on the server, from how long the instance has been installed, whether an
	 * administrator has switched the asking off, and what this browser last answered and when. None
	 * of those are readable here - the install timestamp needs authentication and this endpoint has
	 * none - and a privacy gate settled against a clock the browser owns would not be a gate.
	 *
	 * The browser adds exactly one thing the server cannot know: that it was shown the dialog once
	 * and closed it without answering, which leaves no consent row to have recorded it against.
	 */
	mayAsk: boolean;
	/**
	 * How long a browser that was shown the dialog and did not answer is left alone.
	 *
	 * The same number for every caller, straight from the instance's configuration, so it says
	 * nothing about this browser or the licence. It has to travel because the two halves of that
	 * cadence live apart: only the browser knows it closed the dialog, and only the server knows how
	 * long that should count for.
	 */
	reAskAfterDays: number;
}

/**
 * Which page was opened, said as a choice from this list rather than as an address.
 *
 * The Team and Portfolio detail pages are the two whose address holds both a customer's identifier
 * and the name of the view somebody opened. The identifier is theirs and must never leave the
 * browser; the view is one of the few things worth knowing. Naming the pair as a single choice keeps
 * the second without there ever being a value that could carry the first.
 *
 * The values are the names rather than numbers because the server answers and accepts these as
 * text - a numbered mirror would compare false against every response.
 */
export const UsageDataRouteKey = {
	TeamDetail_Features: "TeamDetail_Features",
	TeamDetail_Forecasts: "TeamDetail_Forecasts",
	TeamDetail_Metrics: "TeamDetail_Metrics",
	TeamDetail_Settings: "TeamDetail_Settings",
	TeamDetail_Access: "TeamDetail_Access",
	TeamDetail_Refinement: "TeamDetail_Refinement",
	PortfolioDetail_Features: "PortfolioDetail_Features",
	PortfolioDetail_Metrics: "PortfolioDetail_Metrics",
	PortfolioDetail_Deliveries: "PortfolioDetail_Deliveries",
	PortfolioDetail_Settings: "PortfolioDetail_Settings",
	PortfolioDetail_Access: "PortfolioDetail_Access",
	TeamDetail_Reports: "TeamDetail_Reports",
	PortfolioDetail_Reports: "PortfolioDetail_Reports",
} as const;

export type UsageDataRouteKey =
	(typeof UsageDataRouteKey)[keyof typeof UsageDataRouteKey];

/**
 * Which kind of work tracking system was connected, said as a choice from this list.
 *
 * Deliberately its own list rather than the one the rest of the product stores connections under.
 * That one is append-only for a reason that has nothing to do with usage data - it is persisted by
 * position, so its order cannot move - and tying what leaves this instance to a list kept in that
 * shape means a storage concern decides what a third party is shown.
 *
 * What travels is the kind of system, never the address of one, never its name, and never anything
 * somebody typed while setting it up.
 */
export const UsageDataWorkTrackingSystem = {
	AzureDevOps: "AzureDevOps",
	Jira: "Jira",
	Linear: "Linear",
	Csv: "Csv",
	ServiceNow: "ServiceNow",
} as const;

export type UsageDataWorkTrackingSystem =
	(typeof UsageDataWorkTrackingSystem)[keyof typeof UsageDataWorkTrackingSystem];

/**
 * Which behaviour setting was switched, said as a choice from this list.
 *
 * Usage data's own list, not the keys the product stores these settings under: a setting renamed
 * or added in storage must not start leaving this instance under a new name unannounced.
 *
 * The setting that stops usage data is deliberately missing. Switching it on means nothing leaves
 * from that moment, so only ever seeing it switched off would read as people forever lifting it.
 */
export const UsageDataOptionalFeature = {
	FeatureOrder: "FeatureOrder",
} as const;

export type UsageDataOptionalFeature =
	(typeof UsageDataOptionalFeature)[keyof typeof UsageDataOptionalFeature];

/**
 * When a sizing vote was cast relative to the Team's refinement, said as a choice from this list.
 *
 * A word for the moment, never a date or a time: when somebody votes is one of the few things that
 * tells one voter from another.
 */
export const UsageDataSizingMoment = {
	NoCadence: "NoCadence",
	OnRefinementDay: "OnRefinementDay",
	OnOtherDay: "OnOtherDay",
} as const;

export type UsageDataSizingMoment =
	(typeof UsageDataSizingMoment)[keyof typeof UsageDataSizingMoment];

/**
 * Which verdict the Refinement tab showed on a Refinement day, said as a choice from this list.
 *
 * `None` is the tab showing no number at all. The verdict travels alone: never the range it was
 * judged against, never how many Work Items were ready, never the day or the Team.
 */
export const UsageDataRefinementVerdict = {
	Below: "Below",
	In: "In",
	Above: "Above",
	None: "None",
} as const;

export type UsageDataRefinementVerdict =
	(typeof UsageDataRefinementVerdict)[keyof typeof UsageDataRefinementVerdict];

/**
 * Which Type of report was created, said as a choice from this list.
 *
 * Usage data's own list, not the keys reports are stored under, so a Type added to the product does
 * not start leaving this instance under its storage name before somebody decides it may. Only the
 * Type travels: never the report's name, its days or its numbers.
 */
export const UsageDataReportTemplate = {
	ThenAndNow: "ThenAndNow",
	Metrics: "Metrics",
} as const;

export type UsageDataReportTemplate =
	(typeof UsageDataReportTemplate)[keyof typeof UsageDataReportTemplate];

/**
 * Which sections a report shows when it is created, said as choices from this list.
 *
 * Usage data's own list, not the metric keys reports are stored under. Only which sections are shown travels: never the
 * numbers inside one, nor the order they are in.
 */
export const UsageDataReportSection = {
	Wip: "Wip",
	CycleTime: "CycleTime",
	WorkItemAge: "WorkItemAge",
	Throughput: "Throughput",
	Arrivals: "Arrivals",
} as const;

export type UsageDataReportSection =
	(typeof UsageDataReportSection)[keyof typeof UsageDataReportSection];

/**
 * When the Teams and Portfolios on a connection update after its Additional Fields changed, said as
 * a choice from this list: straight away, or with the next scheduled update. Only the answer
 * travels, never the connection, its fields or how many Teams and Portfolios use it.
 */
export const UsageDataUpdates = {
	Now: "Now",
	Later: "Later",
} as const;

export type UsageDataUpdates =
	(typeof UsageDataUpdates)[keyof typeof UsageDataUpdates];

/**
 * How many Features the page a tab opening came from holds, said as a band from this list. The count
 * itself never travels: a band is coarse enough that it cannot tell one instance from another.
 */
export const UsageDataFeaturesHeld = {
	UpTo20: "UpTo20",
	From21To50: "From21To50",
	From51To100: "From51To100",
	From101To399: "From101To399",
	From400: "From400",
	Unknown: "Unknown",
} as const;

export type UsageDataFeaturesHeld =
	(typeof UsageDataFeaturesHeld)[keyof typeof UsageDataFeaturesHeld];

/**
 * Where a level sits, counted from the Teams, as a plain whole number: the Teams are the first place, so the level right
 * above them is 2. Only the number travels, never the level's name, its id or how many levels there are.
 */
export type UsageDataLevelPlace = number & {
	readonly __levelPlace: unique symbol;
};

/** No organization comes near this many levels; the cap keeps a large number, which could pass for an id, from travelling. */
const HIGHEST_LEVEL_PLACE = 100;

/** The place of a level above the Teams, from its ordinal; the Teams' own level is never added or removed. */
export const usageDataLevelPlaceOf = (ordinal: number): UsageDataLevelPlace => {
	if (
		!Number.isInteger(ordinal) ||
		ordinal < PLACE_RIGHT_ABOVE_THE_LEAF_UNITS ||
		ordinal > HIGHEST_LEVEL_PLACE
	) {
		throw new RangeError(
			`Only a level above the Teams, on a place from ${PLACE_RIGHT_ABOVE_THE_LEAF_UNITS} to ${HIGHEST_LEVEL_PLACE}, has a place to report, but ordinal ${ordinal} was given. Report the place of the level that was added or removed.`,
		);
	}
	return ordinal as UsageDataLevelPlace;
};

export const USAGE_DATA_DOCS_URL =
	"https://docs.lighthouse.letpeople.work/settings/usagedata.html";

/**
 * The one promise the dialog makes about content, rather than a list of what is sent.
 *
 * What *is* sent lives on the linked page instead: it grows as the feature does, and a list inside
 * a dialog goes stale silently while still looking authoritative. This list is the opposite - it is
 * a boundary, so it changes rarely and a reader deciding in the moment needs it in front of them.
 *
 * The dialog's own tests deliberately keep a separate copy. A test that imported this would only be
 * asserting that the code equals itself.
 */
export const USAGE_DATA_NEVER_SENT = [
	"work item titles",
	"queries",
	"names",
	"URLs",
	"email addresses",
	"or any free text you have typed",
] as const;
