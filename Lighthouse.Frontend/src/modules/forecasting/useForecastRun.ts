import { useCallback, useLayoutEffect, useRef, useState } from "react";
import { useErrorSnackbar } from "../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useDebouncedRevisionRun } from "../../hooks/useDebouncedRevisionRun";
import type { ForecastedUnit } from "./reads/forecastedUnit";

/** The run itself changes with every input, and that alone restarts the waiting. */
const REVISION = 1;

type Kept<TInput, TResult> = {
	readonly input: TInput;
	readonly result: TResult;
};

type ForecastRun<TInput, TResult> = {
	readonly unit: ForecastedUnit;
	/** Null while there is nothing to ask. Must stay the same object until the reader changes something. */
	readonly input: TInput | null;
	readonly ask: (unit: ForecastedUnit, input: TInput) => Promise<TResult>;
	readonly failureMessage: string;
	/** Told of every answer that arrives, also of one that is no longer shown. */
	readonly onAnswered?: () => void;
};

/**
 * Asks for a forecast once the reader has stopped changing the input, and shows only the answer to the newest question.
 * The result is kept with the input it answers, because after a failure the last result stays while the input moves on.
 */
export function useForecastRun<TInput, TResult>({
	unit: { level, number },
	input,
	ask,
	failureMessage,
	onAnswered,
}: ForecastRun<TInput, TResult>) {
	const [kept, setKept] = useState<Kept<TInput, TResult> | null>(null);
	const newestQuestion = useRef(0);
	const { showError } = useErrorSnackbar();

	const clear = useCallback(() => {
		newestQuestion.current += 1;
		setKept(null);
	}, []);

	const run = useCallback(async () => {
		if (input === null) return;

		newestQuestion.current += 1;
		const question = newestQuestion.current;
		const isNewest = () => question === newestQuestion.current;
		try {
			const result = await ask({ level, number }, input);
			onAnswered?.();
			if (isNewest()) setKept({ input, result });
		} catch (error) {
			if (isNewest())
				showError(error instanceof Error ? error.message : failureMessage);
		}
	}, [level, number, input, ask, onAnswered, failureMessage, showError]);

	useDebouncedRevisionRun(REVISION, run);

	// Before the screen is painted, so the figures of one unit are never seen on the page of another.
	// biome-ignore lint/correctness/useExhaustiveDependencies: the unit is not read here, it is what this waits for.
	useLayoutEffect(clear, [level, number, clear]);

	// An emptied input is the newest question and needs no pause: its answer is nothing, and none on its way may appear.
	useLayoutEffect(() => {
		if (input === null) clear();
	}, [input, clear]);

	return { kept, clear };
}
