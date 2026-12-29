import type { IFeatureService } from "../../../services/Api/FeatureService";
import { type MetricRead, readOf } from "./metricRead";

/** The name of each parent by its reference; a parent the server does not know has none. */
export type ParentNames = ReadonlyMap<string, string>;

/** What the parents of some items are called. The items hold only the reference of their parent. */
export const parentNamesRead = (
	service: Pick<IFeatureService, "getFeaturesByReferences">,
	references: readonly string[],
): MetricRead<ParentNames> =>
	readOf({
		name: "parentNames",
		askedOf: () => ({ references }),
		answer: async (_unit, asked) => {
			const parents = await service.getFeaturesByReferences([
				...asked.references,
			]);
			return new Map(
				parents.map(({ referenceId, name }) => [referenceId, name]),
			);
		},
		failureMessage: "Error fetching the names of the parents:",
	});
