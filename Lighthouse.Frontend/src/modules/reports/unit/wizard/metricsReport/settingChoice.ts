import type React from "react";
import type { IReportOwner } from "../../../models/Report";
import type { StoredChartSettings } from "../../metricsReport/reportChartSettings";

/** What the control of one setting of a section is handed. */
export interface SettingChoiceProps {
	readonly chart: string;
	/** The unit the report is for; a choice that asks the unit is not drawn without one. */
	readonly unit: IReportOwner | undefined;
	readonly settings: StoredChartSettings;
	readonly set: (change: StoredChartSettings) => void;
	readonly disabled: boolean;
	readonly getTerm: (key: string) => string;
	/** What the unit calls the items whose size is measured. */
	readonly sizedItems: string;
}

export type SettingChoice = React.FC<SettingChoiceProps>;
