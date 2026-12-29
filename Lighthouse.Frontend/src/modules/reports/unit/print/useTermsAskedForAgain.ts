import { useEffect, useRef } from "react";
import type { PrintTerms } from "./printTerms";

/**
 * The app reads its terms once and never again on its own, so an export that finds them failed asks once more, and
 * says it is still asking until an answer to that ask has begun, so the report is not drawn against the old failure.
 * Terms that never change are given up on with everything else when time runs out.
 */
export const useTermsAskedForAgain = (
	terms: PrintTerms,
	timedOut: boolean,
): boolean => {
	const termsAtMount = useRef(terms);

	useEffect(() => {
		const { error, refetch } = termsAtMount.current;
		// biome-ignore lint/plugin/no-floating-refetch: this refetch is typed to return nothing, so there is no promise to handle
		if (error !== null) refetch();
	}, []);

	const failedAtMount = termsAtMount.current.error !== null;
	return failedAtMount && terms === termsAtMount.current && !timedOut;
};
