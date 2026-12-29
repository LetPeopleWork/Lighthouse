import type React from "react";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { useTerminology } from "../../../../services/TerminologyContext";
import type { IReport } from "../../models/Report";
import type { IReportMetric } from "../../models/thenAndNowReport";
import { metricNameOf, panelTitleOf } from "./reportPanelRegistry";
import { shownSectionsOf } from "./shownSections";
import UnsupportedMetricPanel from "./UnsupportedMetricPanel";

/** A metric shown on a report made before it was captured reads as not captured on both sides. */
const NOTHING_CAPTURED: IReportMetric = { atThen: {}, atNow: {} };

/** The report's shown sections, each in its own panel with the numbers chosen for it, in the report's order. */
const ReportPanels: React.FC<{ readonly report: IReport }> = ({ report }) => {
	const { getTerm } = useTerminology();
	const workItem = getTerm(TERMINOLOGY_KEYS.WORK_ITEM);
	const workItems = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);

	return shownSectionsOf(report).map((section) => {
		const { key, panel } = section;
		if (panel === null)
			return (
				<UnsupportedMetricPanel key={key} name={metricNameOf(key, getTerm)} />
			);
		const Panel = panel.component;
		return (
			<Panel
				key={key}
				title={panelTitleOf(key, getTerm)}
				metric={report.thenAndNow.metrics[key] ?? NOTHING_CAPTURED}
				lines={section.shown}
				chosen={section.chosen}
				workItem={workItem}
				workItems={workItems}
				directionOfGood={panel.directionOfGood}
			/>
		);
	});
};

export default ReportPanels;
