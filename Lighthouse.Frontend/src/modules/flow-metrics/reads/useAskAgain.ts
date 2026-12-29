import { type Query, useQueryClient } from "@tanstack/react-query";
import type { UnitKey } from "../charts/chartUnit";

const isAbout = ({ queryKey }: Query, { level, number }: UnitKey): boolean =>
	queryKey.some(
		(part) =>
			typeof part === "object" &&
			part !== null &&
			"level" in part &&
			"number" in part &&
			part.level === level &&
			part.number === number,
	);

/**
 * Asks again every answer about the unit that failed, and nothing that has answered. Charts share answers, so one Retry
 * may bring several of them back.
 */
export function useAskAgain(unit: UnitKey): () => void {
	const queryClient = useQueryClient();
	return () => {
		const failed = new Set(
			queryClient.getQueryCache().findAll({
				queryKey: ["flowMetrics"],
				predicate: (query) =>
					query.state.status === "error" && isAbout(query, unit),
			}),
		);
		// A failed read is switched off until it is reset, so refetching alone would pass it over.
		queryClient
			.resetQueries({ predicate: (query) => failed.has(query) })
			.catch(() => undefined);
	};
}
