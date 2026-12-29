import type React from "react";
import { useTerminology } from "../../../../../services/TerminologyContext";
import type { ReportMetricKey } from "../../../models/Report";
import { metricNameOf } from "../../panels/reportPanelRegistry";
import type { ReportTypeStepProps } from "../reportTypeStepProps";
import SectionsStep, { type ListedSection } from "../sections/SectionsStep";
import MetricNumbersChoice from "./MetricNumbersChoice";
import { offeredNumbersOf, withNumberTicked } from "./metricNumbers";
import {
	isCaptured,
	listedMetricsOf,
	moveSection,
	shownMetricsOf,
	withMetricTicked,
} from "./sectionsDraft";
import { nameOf, type ThenAndNowDraft } from "./thenAndNowDraft";

const NOT_CAPTURED = "Not captured for this report";

/** The Sections step with the metrics of Then & Now as its sections. */
const ThenAndNowSectionsStep: React.FC<
	Readonly<ReportTypeStepProps<ThenAndNowDraft>>
> = ({
	templates,
	draft,
	onChange,
	notesInPdf,
	onNotesInPdfChange,
	disabled,
}) => {
	const { getTerm } = useTerminology();
	const shown = shownMetricsOf(draft, templates);

	const settingsOf = (key: ReportMetricKey, name: string) => {
		const offered = offeredNumbersOf(draft, templates, key);
		return offered.length === 0 ? undefined : (
			<MetricNumbersChoice
				name={name}
				offered={offered}
				disabled={disabled}
				onTick={(number, ticked) =>
					onChange(withNumberTicked(draft, templates, key, number, ticked))
				}
			/>
		);
	};

	const listedSectionOf = (key: ReportMetricKey): ListedSection => {
		const name = metricNameOf(key, getTerm);
		const ticked = shown.includes(key);
		return {
			id: key,
			name,
			ticked,
			notAddableBecause: isCaptured(draft, key) ? undefined : NOT_CAPTURED,
			settings: ticked ? settingsOf(key, name) : undefined,
		};
	};

	return (
		<SectionsStep
			draft={draft}
			onChange={onChange}
			disabled={disabled}
			sections={listedMetricsOf(draft, templates).map(listedSectionOf)}
			isEmpty={shown.length === 0}
			withTicked={(current, id, ticked) =>
				withMetricTicked(current, templates, id as ReportMetricKey, ticked)
			}
			withMoved={(current, id, direction) =>
				moveSection(current, templates, id as ReportMetricKey, direction)
			}
			nameOf={(current) => nameOf(current, templates)}
			withName={(current, name) => ({ ...current, name })}
			notesInPdf={notesInPdf}
			onNotesInPdfChange={onNotesInPdfChange}
		/>
	);
};

export default ThenAndNowSectionsStep;
