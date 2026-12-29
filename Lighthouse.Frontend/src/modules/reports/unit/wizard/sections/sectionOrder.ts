/** The ids with one of them a place higher or lower; the very same list when it is at that end, or not in it. */
export const moved = (
	ids: readonly string[],
	id: string,
	direction: "up" | "down",
): readonly string[] => {
	const from = ids.indexOf(id);
	const to = direction === "up" ? from - 1 : from + 1;
	const neighbour = ids[to];
	return from < 0 || neighbour === undefined
		? ids
		: ids.with(from, neighbour).with(to, id);
};
