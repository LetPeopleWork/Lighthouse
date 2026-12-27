import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import type { RagTerms } from "./ragTypes";

/** The reader's own words for what the ratings talk about. */
export function useRagTerms(): RagTerms {
	const { getTerm } = useTerminology();
	return {
		workItem: getTerm(TERMINOLOGY_KEYS.WORK_ITEM),
		workItems: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
		feature: getTerm(TERMINOLOGY_KEYS.FEATURE),
		features: getTerm(TERMINOLOGY_KEYS.FEATURES),
		cycleTime: getTerm(TERMINOLOGY_KEYS.CYCLE_TIME),
		throughput: getTerm(TERMINOLOGY_KEYS.THROUGHPUT),
		wip: getTerm(TERMINOLOGY_KEYS.WIP),
		workItemAge: getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE),
		blocked: getTerm(TERMINOLOGY_KEYS.BLOCKED),
		sle: getTerm(TERMINOLOGY_KEYS.SLE),
	};
}
