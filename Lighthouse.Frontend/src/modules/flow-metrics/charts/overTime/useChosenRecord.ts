import { useQueries } from "@tanstack/react-query";
import { useState } from "react";
import type { DayRange, MetricRead, UnitAsked } from "../../reads/metricRead";
import { questionFor, usePrintedSince } from "../../reads/printedSince";
import { useMetricRead } from "../../reads/useMetricRead";

/**
 * The record a reader has chosen on a chart over time. The records chosen before stay held for the same range, so
 * choosing one again asks nothing.
 */
export function useChosenRecord<V>(
	read: MetricRead<V>,
	unit: UnitAsked,
	range: DayRange,
	isWanted = true,
) {
	const shown = `${unit.level}|${unit.number}|${unit.updatedAt}|${range.from}|${range.to}`;
	const [chosen, setChosen] = useState({ shown, reads: [read] });
	const held = chosen.shown === shown ? chosen.reads : [];
	if (chosen.shown !== shown || !held.includes(read)) {
		setChosen({ shown, reads: held.includes(read) ? held : [...held, read] });
	}
	const printedSince = usePrintedSince();
	useQueries({
		queries: held.map((earlier: MetricRead<V>) =>
			questionFor(earlier, unit, range, isWanted, printedSince),
		),
	});
	const { answer, progress } = useMetricRead(read, unit, range, isWanted);

	// From the first answer on there is a picture to dim, so a reader can still choose again while the chosen
	// record is on its way.
	const [hasAnswered, setHasAnswered] = useState(false);
	if (!hasAnswered && answer !== null) setHasAnswered(true);

	return { answer, progress, hasContentToDim: hasAnswered || answer !== null };
}
