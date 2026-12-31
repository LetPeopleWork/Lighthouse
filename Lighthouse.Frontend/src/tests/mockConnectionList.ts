import { type Mock, vi } from "vitest";
import type { IConnectionsApi } from "../modules/connections/ConnectionsApi";
import { createMockConnectionsApi } from "./MockApiServiceProvider";

const unanswered = () => vi.fn(() => new Promise<never>(() => {}));

/**
 * The connections port for a screen that only needs the list to hold one connection. The fields and mappings of a
 * connection never answer unless the test gives them an answer.
 */
export const createMockConnectionList = (): Omit<
	IConnectionsApi,
	"getConnections" | "getConnectionChoices"
> & {
	getConnections: Mock;
	getConnectionChoices: Mock;
} => ({
	...createMockConnectionsApi([{ id: 1 } as never]),
	getConnections: vi.fn().mockResolvedValue([{ id: 1 }]),
	getConnectionChoices: vi.fn().mockResolvedValue([{ id: 1 }]),
	getAdditionalFields: unanswered(),
	getWriteBackMappings: unanswered(),
});
