import { useQueries } from "@tanstack/react-query";
import { type ReactNode, useState } from "react";
import type { CategoryKey } from "../../../pages/Common/MetricsView/categoryMetadata";
import type { ChartUnit } from "../charts/chartUnit";
import { LastAnswers, LastAnswersContext } from "../reads/lastAnswers";
import type { DayRange } from "../reads/metricRead";
import { readsOfCategories } from "./movedWidgets";

type KeptReadsProps = {
	readonly unit: ChartUnit;
	readonly range: DayRange;
	/** Every category the reader has opened for this unit and range. */
	readonly categories: readonly CategoryKey[];
	readonly children: ReactNode;
};

/** Keeps the answers of every opened category while its charts are off screen, so coming back asks nothing. */
export const KeptReads = ({
	unit,
	range,
	categories,
	children,
}: KeptReadsProps) => {
	const [lastAnswers] = useState(() => new LastAnswers());
	const reads = readsOfCategories(categories, unit);
	const kept = useQueries({
		queries: reads.map((read) => read.live(unit, range)),
	});
	// An answer that lands while its chart is off screen is still the older picture to dim later.
	for (const [index, { isSuccess, data }] of kept.entries()) {
		if (isSuccess) lastAnswers.record(reads[index], unit, data);
	}

	return (
		<LastAnswersContext.Provider value={lastAnswers}>
			{children}
		</LastAnswersContext.Provider>
	);
};
