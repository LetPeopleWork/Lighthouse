import type { IBaseSettings } from "../Common/BaseSettings";
import type { IRefinementSettings } from "../Refinement/Refinement";

export const DEFAULT_THROUGHPUT_HISTORY_DAYS = 90;
export const DEFAULT_FEATURE_WIP = 1;

export interface ITeamSettings extends IBaseSettings {
	throughputHistory: number;
	useFixedDatesForThroughput: boolean;
	throughputHistoryStartDate: Date;
	throughputHistoryEndDate: Date;
	featureWIP: number;
	forecastFilterRuleSetJson?: string | null;
	refinement?: IRefinementSettings | null;
}
