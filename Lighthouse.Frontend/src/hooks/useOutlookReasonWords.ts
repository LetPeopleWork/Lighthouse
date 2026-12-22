import { useMemo } from "react";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import { useTerminology } from "../services/TerminologyContext";
import type { OutlookReasonWords } from "../utils/forecast/outlookReasonLines";

/** This instance's own words for what a missing forecast is explained with. */
export const useOutlookReasonWords = (): OutlookReasonWords => {
	const { getTerm } = useTerminology();

	return useMemo(
		() => ({
			feature: getTerm(TERMINOLOGY_KEYS.FEATURE),
			features: getTerm(TERMINOLOGY_KEYS.FEATURES),
			workItems: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
			team: getTerm(TERMINOLOGY_KEYS.TEAM),
			teams: getTerm(TERMINOLOGY_KEYS.TEAMS),
		}),
		[getTerm],
	);
};
