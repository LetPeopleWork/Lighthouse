import { graphql } from "../../../generated";
import type { ItemsPerDayFieldsFragment } from "../../../generated/graphql";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import type { IWorkItem } from "../../../models/WorkItem";
import { itemOf } from "./flowItemFields";

graphql(`
	fragment ItemsPerDayFields on ItemsPerDay {
		total
		days {
			itemIds
		}
		items {
			...FlowItemFields
			...FlowItemListedFields
		}
		blackoutDays
	}
`);

/** The answer names each item once and its days by id; the charts read the items day by day. */
export const itemsPerDayOf = ({
	total,
	days,
	items,
	blackoutDays,
}: ItemsPerDayFieldsFragment): RunChartData => {
	const itemsById = new Map<number, IWorkItem>(
		items.map((item) => [item.id, itemOf(item)]),
	);
	const itemsOn = (itemIds: readonly number[]) =>
		itemIds.flatMap((id) => itemsById.get(id) ?? []);

	return new RunChartData(
		Object.fromEntries(
			days.map(({ itemIds }, index) => [index, itemsOn(itemIds)]),
		),
		days.length,
		total,
		blackoutDays,
	);
};
