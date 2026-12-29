import type { QueryClient, QueryKey } from "@tanstack/react-query";

/**
 * Drops an answer from the cache as soon as nothing on screen shows it. Dropped any earlier, a page that still shows it
 * would ask for it again.
 */
export const forgetOnceUnwatched = (
	queryClient: QueryClient,
	queryKey: QueryKey,
): void => {
	const cache = queryClient.getQueryCache();
	const query = cache.find({ queryKey, exact: true });
	if (query === undefined) {
		return;
	}
	if (query.getObserversCount() === 0) {
		cache.remove(query);
		return;
	}
	const stopListening = cache.subscribe((event) => {
		if (event.query === query && query.getObserversCount() === 0) {
			stopListening();
			cache.remove(query);
		}
	});
};
