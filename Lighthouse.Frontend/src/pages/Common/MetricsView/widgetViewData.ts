import type {
	WorkItemsDialogContextId,
	WorkItemsDialogOwnerKind,
} from "../../../components/Common/WorkItemsDialog/workItemsDialogContexts";
import type { ISleRisk } from "../../../models/Metrics/SleRisk";
import type { OpenToReader } from "../../../models/OpenToReader";
import type { IWorkItem } from "../../../models/WorkItem";
import {
	buildSleRiskColumnDescriptor,
	sleRiskColumnDescription,
	sleRiskColumnHeaderName,
} from "../../../utils/charts/sleRisk";
import type { ViewDataPayload } from "./WidgetShell";

type ViewDataInputs = {
	readonly title: string;
	readonly ownerKind: WorkItemsDialogOwnerKind;
	readonly inProgressItems: IWorkItem[];
	readonly featuresInProgress: OpenToReader<IWorkItem> | undefined;
	/**
	 * The unit's target in days, taken from the unit rather than from its Service Level Expectation.
	 * That one is withheld unless a probability is set too, and the risk column does not need a
	 * probability.
	 */
	readonly sleRangeInDays: number | undefined;
	readonly sleRiskValues: ISleRisk[];
	readonly terms: {
		workItem: string;
		workItems: string;
		features: string;
		sle: string;
	};
};

export function buildViewData(
	inputs: ViewDataInputs,
): Record<string, ViewDataPayload | undefined> {
	const { terms } = inputs;

	const sleRiskColumn = buildSleRiskColumnDescriptor({
		answers: inputs.sleRiskValues,
		headerName: sleRiskColumnHeaderName(terms.sle),
		description: sleRiskColumnDescription(terms.workItem, terms.sle),
		workItemTerm: terms.workItem,
		workItemsTerm: terms.workItems,
		sleTerm: terms.sle,
		sleRangeInDays: inputs.sleRangeInDays,
	});
	const opens = (context: WorkItemsDialogContextId) => ({
		context,
		ownerKind: inputs.ownerKind,
	});
	const inProgress = opens("inProgress");
	// Every list of what the team has in flight today, and nothing else, carries the risk column —
	// the number answers "will this item breach", which only means something for an item still
	// running. Sharing one base is what stops the next such list from being added without it, which
	// is how two of these four went a release without one.
	const inFlight = {
		title: `${inputs.title} in Progress`,
		items: inputs.inProgressItems,
		...inProgress,
		sleRiskColumn,
	};

	return {
		featuresWorkedOnOverview: inputs.featuresInProgress
			? {
					title: `${terms.features} being Worked On`,
					items: inputs.featuresInProgress.items,
					hiddenCount: inputs.featuresInProgress.hiddenCount,
					hiddenWord: "feature",
					...inProgress,
				}
			: undefined,
		// Every item in flight with its risk, not only the ones at risk — a coach opening this is
		// asking what is behind the number, and the items just under the line are the ones worth
		// seeing before they cross it.
		sleRisk: inFlight,
	};
}
