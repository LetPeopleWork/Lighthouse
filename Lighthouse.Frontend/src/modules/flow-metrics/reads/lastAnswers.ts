import { createContext, useContext, useState } from "react";
import type { MetricRead, UnitAsked } from "./metricRead";

type LastAnswer<V> = { readonly unit: string; readonly answer: V };

const nameOf = ({ level, number }: UnitAsked) => `${level}:${number}`;

/** The latest answer of each read: the older picture a chart dims while the answer for a new range is on its way. */
export class LastAnswers {
	private readonly byRead = new Map<object, LastAnswer<unknown>>();

	record<V>(read: MetricRead<V>, unit: UnitAsked, answer: V): void {
		this.byRead.set(read, { unit: nameOf(unit), answer });
	}

	ofAnyUnit<V>(read: MetricRead<V>): V | undefined {
		return this.lastOf(read)?.answer;
	}

	of<V>(read: MetricRead<V>, unit: UnitAsked): V | undefined {
		const last = this.lastOf(read);
		return last?.unit === nameOf(unit) ? last.answer : undefined;
	}

	private lastOf<V>(read: MetricRead<V>): LastAnswer<V> | undefined {
		return this.byRead.get(read) as LastAnswer<V> | undefined;
	}
}

/** Shares the answers with charts that come and go, so one that comes back still has something to dim. */
export const LastAnswersContext = createContext<LastAnswers | null>(null);

export function useLastAnswers(): LastAnswers {
	const shared = useContext(LastAnswersContext);
	const [own] = useState(() => new LastAnswers());
	return shared ?? own;
}
