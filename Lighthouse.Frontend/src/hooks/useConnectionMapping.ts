import { useCallback, useContext } from "react";
import { typesOnLevel } from "../components/Common/WorkItemTypes/mappedTypes";
import type { IConnectionMapping } from "../models/Mapping/ConnectionMapping";
import type { UnitLevel } from "../models/Mapping/UnitLevel";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import type { PageFreshRead } from "./PageFreshRead";
import {
	usePageFreshKeyedLoader,
	usePageFreshQuery,
} from "./usePageFreshQuery";

const connectionMappingKey = (connectionId: number | undefined) => [
	"connection-mapping",
	connectionId,
];

/**
 * The mapping of one connection, the one read every component that shows it shares. Keyed by the connection, so a
 * late answer for another connection never lands on this one. Without a connection it waits and shows as loading.
 */
export function useConnectionMapping(
	connectionId: number | undefined,
): PageFreshRead<IConnectionMapping> {
	const { connectionMappingService } = useContext(ApiServiceContext);
	return usePageFreshQuery(
		connectionMappingKey(connectionId),
		() => connectionMappingService.getMapping(connectionId ?? 0),
		{ enabled: connectionId !== undefined },
	);
}

/**
 * The names a connection maps to one level, in the level's spelling, through the same shared read as
 * useConnectionMapping, for a form that needs them when a person changes the connection or loads a board.
 */
export function useMappedTypesLoader(
	level: UnitLevel,
): (connectionId: number) => Promise<string[]> {
	const { connectionMappingService } = useContext(ApiServiceContext);
	const ask = useCallback(
		(connectionId: number) => connectionMappingService.getMapping(connectionId),
		[connectionMappingService],
	);
	const load = usePageFreshKeyedLoader(connectionMappingKey, ask);
	return useCallback(
		async (connectionId: number) =>
			typesOnLevel(await load(connectionId), level).map((type) => type.name),
		[load, level],
	);
}
