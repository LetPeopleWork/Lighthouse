import { vi } from "vitest";
import { ConnectionsApi } from "../modules/connections/ConnectionsApi";
import type { IWorkTrackingSystemService } from "../services/Api/WorkTrackingSystemService";

/**
 * The connections port answered by the stand-in service a screen test already has. Asked at call time, so a test
 * may still replace an answer after the screen is up.
 */
export const connectionsApiOver = (
	service: IWorkTrackingSystemService,
): ConnectionsApi =>
	Object.assign(new ConnectionsApi(), {
		getConnections: vi.fn(() => service.getConfiguredWorkTrackingSystems()),
		getAdditionalFields: (id: number) => service.getAdditionalFields(id),
		saveAdditionalFields: (
			...asked: Parameters<IWorkTrackingSystemService["saveAdditionalFields"]>
		) => service.saveAdditionalFields(...asked),
		getWriteBackMappings: (id: number) => service.getWriteBackMappings(id),
		saveWriteBackMappings: (
			...asked: Parameters<IWorkTrackingSystemService["saveWriteBackMappings"]>
		) => service.saveWriteBackMappings(...asked),
	}) as unknown as ConnectionsApi;
