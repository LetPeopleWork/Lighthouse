import { act, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { ListedConnection } from "../../../modules/connections";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../../../tests/MockApiServiceProvider";
import { useConnectionDeletion } from "./useConnectionDeletion";

const connectionNamed = (id: number, name: string): ListedConnection => ({
	id,
	name,
	workTrackingSystem: "AzureDevOps",
	authenticationMethodKey: "ado.pat",
	usedBy: { teams: 0, portfolios: 0 },
	additionalFieldDefinitions: [],
	writeBackMappingDefinitions: [],
});

const northwind = connectionNamed(2, "Northwind ADO");
const contoso = connectionNamed(3, "Contoso ADO");

const startDeleting = () => {
	const answers = new Map<number, () => void>();
	const connectionsApi = createMockConnectionsApi([northwind, contoso]);
	connectionsApi.deleteConnection.mockImplementation(
		(id: number) =>
			new Promise<void>((resolve) => {
				answers.set(id, resolve);
			}),
	);
	const onListOutdated = vi.fn();
	const { result } = renderHook(() => useConnectionDeletion(onListOutdated), {
		wrapper: ({ children }: { children: ReactNode }) => (
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({ connectionsApi })}
			>
				{children}
			</ApiServiceContext.Provider>
		),
	});

	return {
		deletion: result,
		onListOutdated,
		deleteAfterAsking: (connection: ListedConnection) => {
			act(() => result.current.ask(connection));
			act(() => {
				result.current.confirm();
			});
		},
		theServerDeletes: ({ id }: ListedConnection) =>
			act(async () => answers.get(id)?.()),
	};
};

describe("deleting a connection", () => {
	it("reads the list again when the answer comes after the dialog was cancelled and none is open", async () => {
		const { deletion, onListOutdated, deleteAfterAsking, theServerDeletes } =
			startDeleting();
		deleteAfterAsking(northwind);
		act(() => deletion.current.cancel());

		await theServerDeletes(northwind);

		expect(deletion.current.question).toBeNull();
		expect(onListOutdated).toHaveBeenCalledTimes(1);
	});

	it("holds Delete back for a connection still on its way when the delete of another one is answered", async () => {
		const { deletion, deleteAfterAsking, theServerDeletes } = startDeleting();
		deleteAfterAsking(northwind);
		deleteAfterAsking(contoso);

		await theServerDeletes(northwind);

		expect(deletion.current.question?.connection).toBe(contoso);
		expect(deletion.current.isDeleting).toBe(true);
	});
});
