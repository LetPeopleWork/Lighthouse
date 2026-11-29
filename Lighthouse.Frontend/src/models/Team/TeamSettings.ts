import type { IBaseSettings } from "../Common/BaseSettings";
import type { IRefinementSettings } from "../Refinement/Refinement";

export const DEFAULT_THROUGHPUT_HISTORY_DAYS = 90;
export const LEAST_FEATURE_WIP = 1;
export const DEFAULT_FEATURE_WIP = LEAST_FEATURE_WIP;
export const FEATURE_WIP_LEAST_HINT = `Must be at least ${LEAST_FEATURE_WIP}`;

export interface ITeamSettings extends IBaseSettings {
	throughputHistory: number;
	useFixedDatesForThroughput: boolean;
	throughputHistoryStartDate: Date;
	throughputHistoryEndDate: Date;
	featureWIP: number;
	forecastFilterRuleSetJson?: string | null;
	refinement?: IRefinementSettings | null;
}
