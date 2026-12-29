import { useCallback, useMemo, useState } from "react";
import type { OpenedReport } from "../../models/Report";
import { printedReportOf } from "./printedReports";
import type { NamedSection, TellSection } from "./printedReportType";
import type { PrintLoadState } from "./printLoadState";
import type { PrintSection } from "./printPageInputs";
import type { PrintTerms } from "./printTerms";

const NONE: readonly NamedSection[] = [];

/** The sections the report names, each on its way until it has told otherwise; none before the report is in. */
export const usePrintedSections = (
	report: OpenedReport | undefined,
	terms: PrintTerms,
): { readonly sections: PrintSection[]; readonly tellSection: TellSection } => {
	const [told, setTold] = useState<Readonly<Record<string, PrintLoadState>>>(
		{},
	);
	const tellSection: TellSection = useCallback(
		(id, state) => setTold((current) => ({ ...current, [id]: state })),
		[],
	);
	const named = useMemo(
		() =>
			report === undefined
				? NONE
				: printedReportOf(report).sectionsOf(report, terms),
		[report, terms],
	);
	const sections = useMemo(
		() =>
			named.map(({ id, title }) => ({ title, state: told[id] ?? "pending" })),
		[named, told],
	);
	return { sections, tellSection };
};
