import { vi } from "vitest";
import { ConnectionsApi } from "../modules/connections/ConnectionsApi";
import type { IWorkTrackingSystemService } from "../services/Api/WorkTrackingSystemService";

const unanswered = () => vi.fn(() => new Promise<never>(() => {}));

/**
 * The connections port for a screen test whose list of connections comes from the stand-in service. The fields and
 * mappings of a connection never answer unless the test gives them an answer.
 */
export const connectionsApiOver = (
	service: IWorkTrackingSystemService,
): ConnectionsApi =>
	Object.assign(new ConnectionsApi(), {
		getConnections: vi.fn(() => service.getConfiguredWorkTrackingSystems()),
		getConnectionChoices: vi.fn(() => service.getConnectionSummaries()),
		getAdditionalFields: unanswered(),
		saveAdditionalFields: vi.fn(),
		getWriteBackMappings: unanswered(),
		saveWriteBackMappings: vi.fn(),
	}) as unknown as ConnectionsApi;
