import type { IWorkItem } from "../../../models/WorkItem";

export function extractWorkItems(
	workItemsPerUnitOfTime?: Record<string, IWorkItem[]>,
): IWorkItem[] {
	if (!workItemsPerUnitOfTime) return [];
	const uniqueById = new Map<number, IWorkItem>();
	addItemsWithoutDuplicates(
		uniqueById,
		Object.values(workItemsPerUnitOfTime).flat(),
	);
	return [...uniqueById.values()];
}

function addItemsWithoutDuplicates(
	lookup: Map<number, IWorkItem>,
	items: IWorkItem[],
): void {
	for (const item of items) {
		if (!lookup.has(item.id)) {
			lookup.set(item.id, item);
		}
	}
}
