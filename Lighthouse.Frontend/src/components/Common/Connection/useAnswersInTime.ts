import { useCallback, useEffect, useRef } from "react";

/**
 * A tracker can take minutes to answer, and meanwhile the form may be changed or left. This tells an answer that still
 * belongs to what is on screen from one that no longer does.
 */
export const useAnswersInTime = () => {
	const round = useRef(0);

	/** Call when what was asked about is no longer what the form shows. */
	const disregardEarlierAnswers = useCallback(() => {
		round.current += 1;
	}, []);

	useEffect(() => disregardEarlierAnswers, [disregardEarlierAnswers]);

	/** Call before asking. The returned function says whether the answer still counts. */
	const beforeAsking = useCallback(() => {
		const asked = round.current;
		return () => round.current === asked;
	}, []);

	return { beforeAsking, disregardEarlierAnswers };
};
