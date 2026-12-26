import type { IReport, ReportMetricKey } from "../../models/Report";
import {
	panelFor,
	type ReportPanelDefinition,
	type ReportPanelLine,
} from "./reportPanelRegistry";

/** A shown section with its panel's lines, split into those it shows and those its creator left out. */
export interface PanelSection {
	readonly key: ReportMetricKey;
	readonly panel: ReportPanelDefinition;
	readonly shown: readonly ReportPanelLine[];
	readonly hidden: readonly ReportPanelLine[];
}

/** A shown metric only a later version knows how to draw. */
export interface UnsupportedSection {
	readonly key: ReportMetricKey;
	readonly panel: null;
}

export type ShownSection = PanelSection | UnsupportedSection;

/**
 * The shown sections of a report in the order the server answered them, a shown metric it has no section for last.
 * The panels and the header both read their lines from here, so they cannot disagree about what is shown.
 */
export const shownSectionsOf = ({
	sections,
	shownMetricKeys,
}: Pick<IReport, "sections" | "shownMetricKeys">): readonly ShownSection[] => {
	const answered = sections.flatMap(
		({ id, metricSettings }): ShownSection[] => {
			const key = shownMetricKeys.find((shownKey) => shownKey === id);
			if (key === undefined) return [];
			const panel = panelFor(key);
			if (panel === undefined) return [{ key, panel: null }];
			// A section without settings, such as Arrivals, offers no choice: its panel reads as a whole.
			const isShown = ({ key: number }: ReportPanelLine) =>
				metricSettings === null || metricSettings.numbers.includes(number);
			return [
				{
					key,
					panel,
					shown: panel.changeLines.filter(isShown),
					hidden: panel.changeLines.filter((line) => !isShown(line)),
				},
			];
		},
	);
	const withoutASection = shownMetricKeys
		.filter((key) => !sections.some(({ id }) => id === key))
		.map((key) => ({ key, panel: null }));
	return [...answered, ...withoutASection];
};
