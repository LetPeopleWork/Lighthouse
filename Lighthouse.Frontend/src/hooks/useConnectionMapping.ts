import { useContext } from "react";
import type { IConnectionMapping } from "../models/Mapping/ConnectionMapping";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import type { PageFreshRead } from "./PageFreshRead";
import { usePageFreshQuery } from "./usePageFreshQuery";

/**
 * The mapping of one connection, the one read every component that shows it shares. Keyed by the connection, so a
 * late answer for another connection never lands on this one.
 */
export function useConnectionMapping(
	connectionId: number,
): PageFreshRead<IConnectionMapping> {
	const { connectionMappingService } = useContext(ApiServiceContext);
	return usePageFreshQuery(["connection-mapping", connectionId], () =>
		connectionMappingService.getMapping(connectionId),
	);
}
