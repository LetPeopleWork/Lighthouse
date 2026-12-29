import type { OfferedSection } from "./reportTypeSections";

export interface SectionGroup {
	heading?: string;
	/** How many sections the group offers, whatever the search finds. */
	count: number;
	sections: readonly OfferedSection[];
}

export const groupsOf = (
	_offered: readonly OfferedSection[],
	_search: string,
): readonly SectionGroup[] => [];
