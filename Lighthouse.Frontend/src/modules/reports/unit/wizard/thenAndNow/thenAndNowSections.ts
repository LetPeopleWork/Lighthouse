import type { IReportTemplates, ReportMetricKey } from "../../../models/Report";
import { metricNameOf, panelFor } from "../../panels/reportPanelRegistry";
import type { ReportTypeSections } from "../sections/reportTypeSections";
import { moved } from "../sections/sectionOrder";
import MetricNumbersChoice from "./MetricNumbersChoice";
import { everyShownMetricHasANumber } from "./metricNumbers";
import {
	isCaptured,
	offeredMetricsOf,
	sectionsOf,
	shownMetricsOf,
} from "./sectionsDraft";
import { nameOf, type ThenAndNowDraft } from "./thenAndNowDraft";

const NOT_CAPTURED = "Not captured for this report";

/** The shown metrics this version has a panel for, in the report's order. */
const listedMetricsOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): ReportMetricKey[] => {
	const shown = shownMetricsOf(draft, templates);
	return sectionsOf(draft, templates)
		.map(({ id }) => id as ReportMetricKey)
		.filter((key) => shown.includes(key) && panelFor(key) !== undefined);
};

/** The metrics of the report as its sections, each there once; a removed one is only hidden and keeps its numbers. */
export const thenAndNowSections: ReportTypeSections<ThenAndNowDraft> = {
	mayRepeat: false,
	offered: (draft, { templates, getTerm }) =>
		offeredMetricsOf(templates).map((key) => ({
			key,
			name: metricNameOf(key, getTerm),
			notAddableBecause: isCaptured(draft, key) ? undefined : NOT_CAPTURED,
		})),
	inReport: (draft, { templates, getTerm }) =>
		listedMetricsOf(draft, templates).map((key) => ({
			id: key,
			key,
			name: metricNameOf(key, getTerm),
		})),
	add: (draft, { templates }, key) => {
		const sections = sectionsOf(draft, templates);
		return {
			...draft,
			shownMetricKeys: [
				...shownMetricsOf(draft, templates),
				key as ReportMetricKey,
			],
			sections: [
				...sections.filter(({ id }) => id !== key),
				...sections.filter(({ id }) => id === key),
			],
		};
	},
	remove: (draft, { templates }, id) => ({
		...draft,
		shownMetricKeys: shownMetricsOf(draft, templates).filter(
			(key) => key !== id,
		),
	}),
	move: (draft, { templates }, id, direction) => {
		const listed: readonly string[] = listedMetricsOf(draft, templates);
		const reordered = moved(listed, id, direction);
		if (reordered === listed) return draft;

		// Only the places of the listed sections are dealt out anew, so every other section stays where it is.
		const sections = sectionsOf(draft, templates);
		return {
			...draft,
			sections: sections.map((section) => {
				const newcomer = reordered[listed.indexOf(section.id)];
				return sections.find((other) => other.id === newcomer) ?? section;
			}),
		};
	},
	nameOf: (draft, { templates }) => nameOf(draft, templates),
	withName: (draft, name) => ({ ...draft, name }),
	isComplete: (draft, { templates }) =>
		everyShownMetricHasANumber(draft, templates),
	Settings: MetricNumbersChoice,
};
