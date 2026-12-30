import { graphql } from "../../../generated";
import type { WidgetStatus } from "../../../pages/Common/MetricsView/widgetStatus";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import type { UnitKey } from "../charts/chartUnit";
import { useChartUnit } from "../charts/useChartUnit";
import { type DayRange, readOf } from "./metricRead";
import { useQuestionOnScreen } from "./useMetricRead";

const document = graphql(`
	query ItemFields($level: Int!, $number: Int!) {
		unit(level: $level, number: $number) {
			itemFields {
				id
				name
			}
		}
	}
`);

const itemFieldsRead = readOf({
	name: "itemFields",
	askedOf: () => ({}),
	answer: async (unitKey) => {
		const { unit } = await askGraphQl(document, unitKey);
		return unit ? [...unit.itemFields] : undefined;
	},
	failureMessage: "Error fetching the names of the additional fields:",
});

/** Without the unit nothing is asked, so its failure is the end of this read too. */
export const itemFieldsStateOf = (
	isWanted: boolean,
	unitStatus: WidgetStatus,
	hasAnswer: boolean,
	isError: boolean,
) => {
	const isFailed = isWanted && (isError || unitStatus === "error");
	return { isPending: isWanted && !hasAnswer && !isFailed, isFailed };
};

/** What the unit's additional fields are called, asked only where one of them is shown. */
export function useItemFields(
	unit: UnitKey,
	range: DayRange,
	isWanted: boolean,
) {
	const { unit: asked, status } = useChartUnit(unit);
	const { data, isError } = useQuestionOnScreen(
		itemFieldsRead,
		asked ?? { ...unit, updatedAt: 0 },
		range,
		isWanted && asked !== null,
	);
	return {
		fields: data ?? [],
		...itemFieldsStateOf(isWanted, status, data !== undefined, isError),
	};
}
