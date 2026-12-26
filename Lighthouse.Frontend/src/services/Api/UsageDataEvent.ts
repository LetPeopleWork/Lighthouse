import type {
	UsageDataFeaturesHeld,
	UsageDataLevelPlace,
	UsageDataOptionalFeature,
	UsageDataRefinementVerdict,
	UsageDataReportSection,
	UsageDataReportTemplate,
	UsageDataRouteKey,
	UsageDataSizingMoment,
	UsageDataUpdates,
	UsageDataWorkTrackingSystem,
} from "../../models/UsageData/UsageData";
import type { UsageDataEventName } from "./UsageDataEventName";

/**
 * One thing that happened. Nothing here is text: choices from closed lists and numbers, so there is
 * no field in which a page address, a name somebody picked or a sentence somebody typed could
 * travel - not because the sender is careful, but because no such field exists.
 *
 * Only the two tab openings say which page somebody was on. The rest are things somebody did, which
 * happen on no particular page, and the server refuses one that names a page anyway.
 */
export interface IUsageDataEvent {
	name: UsageDataEventName;
	route?: UsageDataRouteKey;
	/** Only on a connection being set up, and only ever the kind of system, never one of yours. */
	workTrackingSystem?: UsageDataWorkTrackingSystem;
	/** Only on a behaviour setting being switched: which one, from usage data's own list. */
	optionalFeature?: UsageDataOptionalFeature;
	/** Only on a behaviour setting being switched: whether it is now on. */
	enabled?: boolean;
	/** Only on a sizing vote and on the vote that made a Work Item Ready: when it happened relative to the Team's refinement. */
	sizingMoment?: UsageDataSizingMoment;
	/** Only on a Refinement day's verdict being shown: which verdict the Refinement tab showed. */
	refinementVerdict?: UsageDataRefinementVerdict;
	/** Only when a report is created or opened: its Type, from usage data's own list. */
	reportTemplate?: UsageDataReportTemplate;
	/** Only when a report is created: which sections it shows, from usage data's own list. */
	reportSections?: UsageDataReportSection[];
	/** Only on a connection's Additional Fields being changed: whether its updates run now or later. */
	updates?: UsageDataUpdates;
	/** Only on the two tab openings: how many Features the page holds, as a band and never the number. */
	featuresHeld?: UsageDataFeaturesHeld;
	levelPlace?: UsageDataLevelPlace;
	/** How long before this batch was handed in the thing happened, so a reader can order them. */
	offsetMs: number;
	sequence: number;
}
