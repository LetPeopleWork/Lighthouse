import { useContext } from "react";
import { ItemSizeWord } from "../../../hooks/ItemSizeWord";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { WidgetKey } from "../../../pages/Common/MetricsView/categoryMetadata";
import {
	getWidgetInfo,
	type WidgetInfoEntry,
	type WidgetInfoOwner,
} from "../../../pages/Common/MetricsView/widgetInfoMetadata";
import { useTerminology } from "../../../services/TerminologyContext";
import { ownerKindOf, type UnitKey } from "../charts/chartUnit";

/** What a chart shows, explained in the words of the unit it is drawn for. */
export function useChartInfo(
	unit: UnitKey,
): (chart: WidgetKey) => WidgetInfoEntry | undefined {
	const { getTerm } = useTerminology();
	const sizedBy = useContext(ItemSizeWord);
	const owner: WidgetInfoOwner = {
		kind: ownerKindOf(unit),
		terms: {
			feature: getTerm(TERMINOLOGY_KEYS.FEATURE),
			features: getTerm(TERMINOLOGY_KEYS.FEATURES),
			team: getTerm(TERMINOLOGY_KEYS.TEAM),
			workItems: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
			workItem: getTerm(TERMINOLOGY_KEYS.WORK_ITEM),
			cycleTime: getTerm(TERMINOLOGY_KEYS.CYCLE_TIME),
			sizedBy: sizedBy?.plural ?? null,
		},
	};
	return (chart) => getWidgetInfo(chart, owner);
}
