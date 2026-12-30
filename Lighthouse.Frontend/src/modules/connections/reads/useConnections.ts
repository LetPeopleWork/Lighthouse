import { useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import {
	CONNECTIONS_QUERY_KEY,
	type ConnectionListState,
	listStateOf,
} from "../../../hooks/useConfiguredConnections";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ListedConnection } from "./connectionFromAnswer";

export const useConnections = (): ConnectionListState<ListedConnection> => {
	const { connectionsApi } = useContext(ApiServiceContext);
	return listStateOf(
		useQuery({
			queryKey: CONNECTIONS_QUERY_KEY,
			queryFn: () => connectionsApi.getConnections(),
			refetchOnWindowFocus: false,
		}),
	);
};
