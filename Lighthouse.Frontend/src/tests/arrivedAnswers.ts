import type { QueryClient } from "@tanstack/react-query";

/**
 * How many answers have reached the client so far. An answer that nothing shows any more is dropped
 * the moment it lands, so counting the answers that are kept would miss it.
 */
export const countArrivedAnswers = (client: QueryClient): (() => number) => {
	let arrived = 0;
	client.getQueryCache().subscribe((event) => {
		if (event.type === "updated" && event.action.type === "success") arrived++;
	});
	return () => arrived;
};
