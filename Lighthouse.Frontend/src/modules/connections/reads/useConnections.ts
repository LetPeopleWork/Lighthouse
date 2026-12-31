import {
	type UseQueryResult,
	useQuery,
	useQueryClient,
} from "@tanstack/react-query";
import { useCallback, useContext } from "react";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ListedConnection } from "./connectionFromAnswer";

const CONNECTIONS_QUERY_KEY = ["connections"] as const;

/** The list of connections, as far as it can truthfully be told. */
export type ConnectionListState =
	| { status: "loading" }
	| { status: "refused" }
	| { status: "failed" }
	| { status: "ready"; connections: ListedConnection[] };

export const CONNECTIONS_REFUSED_MESSAGE =
	"You don't have access to the connections list. Ask a Lighthouse administrator to check your roles.";

const listStateOf = (
	list: UseQueryResult<ListedConnection[]>,
): ConnectionListState => {
	if (list.isError) {
		const refused = list.error instanceof ApiError && list.error.code === 403;
		return { status: refused ? "refused" : "failed" };
	}
	if (list.data === undefined) {
		return { status: "loading" };
	}
	return { status: "ready", connections: list.data };
};

/**
 * Drops the remembered list after a connection was added, changed or removed, so the next reader asks the
 * server again instead of showing the list from before as if it were current. A list on screen asks again at once,
 * showing its spinner meanwhile.
 */
export const useForgetConnections = (): (() => void) => {
	const queryClient = useQueryClient();
	return useCallback(() => {
		queryClient
			.resetQueries({ queryKey: CONNECTIONS_QUERY_KEY })
			.catch(() => undefined);
	}, [queryClient]);
};

/** Reads the list again while what is on screen stays, for a change that leaves the list's shape as it was. */
export const useRefreshConnections = (): (() => void) => {
	const queryClient = useQueryClient();
	return useCallback(() => {
		queryClient
			.invalidateQueries({ queryKey: CONNECTIONS_QUERY_KEY })
			.catch(() => undefined);
	}, [queryClient]);
};

export const useConnections = (): ConnectionListState => {
	const { connectionsApi } = useContext(ApiServiceContext);
	return listStateOf(
		useQuery({
			queryKey: CONNECTIONS_QUERY_KEY,
			queryFn: () => connectionsApi.getConnections(),
			// Someone else may have changed a connection since the last visit, so every visit asks again.
			staleTime: 0,
			refetchOnWindowFocus: false,
		}),
	);
};
