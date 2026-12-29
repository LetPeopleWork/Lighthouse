import type { IReportTemplates, ReportMetricKey } from "../../../models/Report";
import { numberNameOf } from "../../panels/reportPanelRegistry";
import {
	type SectionsDraft,
	sectionsOf,
	shownMetricsOf,
	templateMetricsOf,
} from "./sectionsDraft";

/** A number a metric's section can show, as the step offers it. */
export interface OfferedNumber {
	readonly number: string;
	readonly label: string;
	readonly ticked: boolean;
}

const offeredWordsOf = (
	templates: IReportTemplates,
	key: ReportMetricKey,
): readonly string[] =>
	templateMetricsOf(templates).find((metric) => metric.key === key)?.numbers ??
	[];

const chosenWordsOf = (
	draft: SectionsDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
): readonly string[] =>
	sectionsOf(draft, templates).find(({ id }) => id === key)?.metricSettings
		?.numbers ?? [];

/** The numbers the server offers for the metric that this version has a word for. */
export const offeredNumbersOf = (
	draft: SectionsDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
): readonly OfferedNumber[] => {
	const chosen = chosenWordsOf(draft, templates, key);
	return offeredWordsOf(templates, key).flatMap((number) => {
		const label = numberNameOf(key, number);
		return label === undefined
			? []
			: [{ number, label, ticked: chosen.includes(number) }];
	});
};

/** The draft with one number of a metric ticked or not; from then on every section is sent, in the report's order. */
export const withNumberTicked = <TDraft extends SectionsDraft>(
	draft: TDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
	number: string,
	ticked: boolean,
): TDraft => {
	const chosen = chosenWordsOf(draft, templates, key);
	const numbers = offeredWordsOf(templates, key).filter((offered) =>
		offered === number ? ticked : chosen.includes(offered),
	);
	return {
		...draft,
		sections: sectionsOf(draft, templates).map((section) =>
			section.id === key
				? { ...section, metricSettings: { numbers } }
				: section,
		),
	};
};

/** Whether numbers are offered and none of them is ticked, which a shown metric may not have. */
export const lacksANumber = (offered: readonly OfferedNumber[]): boolean =>
	offered.length > 0 && !offered.some(({ ticked }) => ticked);

/** Whether every shown metric that offers numbers shows at least one of them. */
export const everyShownMetricHasANumber = (
	draft: SectionsDraft,
	templates: IReportTemplates,
): boolean =>
	shownMetricsOf(draft, templates).every(
		(key) => !lacksANumber(offeredNumbersOf(draft, templates, key)),
	);
