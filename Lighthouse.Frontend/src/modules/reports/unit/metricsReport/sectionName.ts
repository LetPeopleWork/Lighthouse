/** A section of a report as the page holds it, its settings as the server answers them. */
export interface NamedSection {
	readonly id: string;
	readonly chart: string;
	readonly title?: string | null;
	readonly settings?: Readonly<Record<string, unknown>> | null;
}

/** What a name needs beside the report itself. */
export interface SectionNameWords {
	readonly getTerm: (key: string) => string;
	/** The name of a Cycle Time of the unit's own, or null when it no longer exists. */
	readonly namedCycleTimeName: (id: number) => string | null;
}

/** What a section of a report is called. */
export const sectionNameOf = (
	_title: string | null | undefined,
	chartName: string,
	_section: NamedSection,
	_sections: readonly NamedSection[],
	_words: SectionNameWords,
): string => chartName;
