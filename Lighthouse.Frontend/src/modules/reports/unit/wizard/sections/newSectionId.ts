const UNSAVED_ID = /^new-(\d+)$/;

/** An id for a section that is not saved yet, unlike any of those given; it never leaves the wizard. */
export const newSectionId = (ids: readonly string[]): string => {
	const taken = ids.map((id) => Number(UNSAVED_ID.exec(id)?.[1] ?? 0));
	return `new-${Math.max(0, ...taken) + 1}`;
};
