import type { OfferedSection } from "./reportTypeSections";

/** The heading of the sections without a category, where others have one. */
const WITHOUT_CATEGORY = "Other";

export interface SectionGroup {
	heading?: string;
	/** How many sections the group offers, whatever the search finds. */
	count: number;
	sections: readonly OfferedSection[];
}

/** The categories in the order the sections first name them; having none counts as one, and comes last. */
const categoriesOf = (
	offered: readonly OfferedSection[],
): (string | undefined)[] => {
	const categories = new Set(offered.map(({ category }) => category));
	const hasSectionsWithout = categories.delete(undefined);
	return hasSectionsWithout ? [...categories, undefined] : [...categories];
};

/** The offered sections whose name holds the search, under headings only while there are two kinds to tell apart. */
export const groupsOf = (
	offered: readonly OfferedSection[],
	search: string,
): readonly SectionGroup[] => {
	const wanted = search.trim().toLowerCase();
	const categories = categoriesOf(offered);
	return categories
		.map((category) => {
			const ofTheCategory = offered.filter(
				(section) => section.category === category,
			);
			return {
				heading:
					categories.length > 1 ? (category ?? WITHOUT_CATEGORY) : undefined,
				count: ofTheCategory.length,
				sections: ofTheCategory.filter(({ name }) =>
					name.toLowerCase().includes(wanted),
				),
			};
		})
		.filter(({ sections }) => sections.length > 0);
};
