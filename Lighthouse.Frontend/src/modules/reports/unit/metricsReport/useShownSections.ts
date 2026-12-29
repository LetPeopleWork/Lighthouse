import type { ChartSettings } from "../../../../components/Common/Charts/chartSettings";
import { useTerminology } from "../../../../services/TerminologyContext";
import { type UnitKey, useChartUnit } from "../../../flow-metrics";
import { chartSettingsOf } from "./reportChartSettings";
import { type NamedSection, sectionNameOf } from "./sectionName";

/** What a section hands the chart it shows: its name and what it is set to. */
export interface ShownSection {
	readonly headingOf: (chartName: string) => string;
	readonly settings: ChartSettings;
}

export function useShownSections(
	unit: UnitKey,
	sections: readonly NamedSection[],
): (section: NamedSection) => ShownSection {
	const { getTerm } = useTerminology();
	const definitions = useChartUnit(unit).unit?.cycleTimeDefinitions;
	const words = {
		getTerm,
		namedCycleTimeName: (id: number) =>
			definitions?.find((definition) => definition.id === id)?.name ?? null,
	};
	return (section) => ({
		headingOf: (chartName) =>
			sectionNameOf(section.title, chartName, section, sections, words),
		settings: chartSettingsOf(section.settings),
	});
}
