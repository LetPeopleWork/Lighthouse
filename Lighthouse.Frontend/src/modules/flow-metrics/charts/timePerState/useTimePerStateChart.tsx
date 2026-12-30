import { useState } from "react";
import CumulativeStateTimeChart from "../../../../components/Common/Charts/CumulativeStateTimeChart";
import CumulativeStateTimeItemPicker from "../../../../components/Common/Charts/CumulativeStateTimeItemPicker";
import CumulativeStateTimeScopeControl from "../../../../components/Common/Charts/CumulativeStateTimeScopeControl";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import ShownChoice from "../../../../components/Common/Charts/ShownChoice";
import WorkItemsDialog from "../../../../components/Common/WorkItemsDialog/WorkItemsDialog";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import type { IWorkItem } from "../../../../models/WorkItem";
import { computeCumulativeStateTimeRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { useTerminology } from "../../../../services/TerminologyContext";
import { type DayRange, questionOf } from "../../reads/metricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";
import { cycleTimeAskedFor, useCycleTimeStillThere } from "../useLostSource";
import { useScopeChoice } from "../useScopeChoice";
import {
	everyState,
	useItemsInState,
	useNarrowedTimePerState,
	useTimePerStateCandidates,
} from "./useTimePerState";

export const timePerStateChartReads = [everyState] as const;

export function useTimePerStateChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const question = questionOf(unit, range);
	const [itemIds, setItemIds] = useState<number[]>([]);
	const ownScope = useScopeChoice(question);
	const [scopeDefinitionId, chooseScope] = useChartChoice("namedCycleTime", [
		ownScope.scopeDefinitionId,
		ownScope.chooseScope,
	]);
	const askedFor = chooseScope === undefined ? scopeDefinitionId : null;
	const asked = cycleTimeAskedFor(unit, askedFor);
	const chosenIds = itemIds.length > 0 ? itemIds : undefined;
	const [opened, setOpened] = useState<{
		readonly state: string;
		readonly question: string;
	} | null>(null);

	const { every, displayed, status } = useNarrowedTimePerState(
		unit,
		range,
		chosenIds,
		asked.isLost ? null : scopeDefinitionId,
	);
	const [pickerOpenedFor, setPickerOpenedFor] = useState<string | null>(null);
	const candidates = useTimePerStateCandidates(
		unit,
		range,
		pickerOpenedFor === question,
	);

	const body = displayed && (
		<>
			<CumulativeStateTimeChart
				data={displayed}
				onBarClick={(state) => setOpened({ state, question })}
				waitStates={[...(unit.waitStates ?? [])]}
				stateMappings={unit.stateMappings ?? []}
				completionFilterEnabled={itemIds.length === 0}
				scopeSlot={
					chooseScope ? (
						<CumulativeStateTimeScopeControl
							namedCycleTimeDefinitions={unit.cycleTimeDefinitions ?? []}
							scopeDefinitionId={scopeDefinitionId}
							onScopeChange={chooseScope}
						/>
					) : (
						asked.chosen && <ShownChoice>{asked.chosen.name}</ShownChoice>
					)
				}
				pickerSlot={
					chooseScope && (
						<CumulativeStateTimeItemPicker
							candidates={candidates.data ?? []}
							candidatesLoaded={candidates.isSuccess}
							selectedItemIds={itemIds}
							onSelectionChange={setItemIds}
							onOpen={() => setPickerOpenedFor(question)}
						/>
					)
				}
			/>
			<StateItemsDialog
				unit={unit}
				range={range}
				state={opened?.question === question ? opened.state : null}
				itemIds={chosenIds}
				onClose={() => setOpened(null)}
			/>
		</>
	);

	const view: ChartView = {
		status,
		hasContentToDim: displayed !== null,
		body,
		header: computeCumulativeStateTimeRag(every?.states ?? [], terms),
	};
	return useCycleTimeStillThere(view, askedFor, unit);
}

type DialogProps = {
	readonly unit: ChartUnit;
	readonly range: DayRange;
	/** Null while no bar is open. */
	readonly state: string | null;
	readonly itemIds: number[] | undefined;
	readonly onClose: () => void;
};

/** The items behind one bar. Each bar is a question of its own, so a late answer stays with its bar. */
function StateItemsDialog({
	unit,
	range,
	state,
	itemIds,
	onClose,
}: DialogProps) {
	const { getTerm } = useTerminology();
	const { status, items } = useItemsInState(unit, range, state, itemIds);
	const daysById = new Map(
		items.map(({ item, days }) => [item.id, Math.round(days * 10) / 10]),
	);

	return (
		<WorkItemsDialog
			open={state !== null}
			title={`${getTerm(TERMINOLOGY_KEYS.WORK_ITEMS)} contributing to ${state ?? ""}`}
			items={items.map(({ item }) => item)}
			context="cumulativeStateTime"
			ownerKind={ownerKindOf(unit)}
			status={status}
			daysContributedColumn={{
				daysFor: (item: IWorkItem) => daysById.get(item.id) ?? 0,
			}}
			onClose={onClose}
		/>
	);
}
