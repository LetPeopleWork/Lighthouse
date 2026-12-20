import type { WorkTrackingSystemType } from "./WorkTrackingSystemConnection";

/** The tracker as a person writes it: "Azure DevOps" and "CSV", not the type's "AzureDevOps" and "Csv". */
export const nameOfTracker = (tracker: WorkTrackingSystemType): string => {
	switch (tracker) {
		case "AzureDevOps":
			return "Azure DevOps";
		case "Csv":
			return "CSV";
		default:
			return tracker;
	}
};
