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
	/** The keys of the panel's choices the section shows. */
	readonly chosen: readonly string[];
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
			const choices = panel.choices.map((choice) => choice.key);
			// A section without settings was never narrowed, so it shows every choice.
			const chosen = choices.filter(
				(choice) => metricSettings?.numbers.includes(choice) ?? true,
			);
			// Only what can be chosen can be left out; any other judged line is always shown.
			const isShown = ({ key: number }: ReportPanelLine) =>
				chosen.includes(number) || !choices.includes(number);
			return [
				{
					key,
					panel,
					shown: panel.changeLines.filter(isShown),
					hidden: panel.changeLines.filter((line) => !isShown(line)),
					chosen,
				},
			];
		},
	);
	const withoutASection = shownMetricKeys
		.filter((key) => !sections.some(({ id }) => id === key))
		.map((key) => ({ key, panel: null }));
	return [...answered, ...withoutASection];
};
