import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import type React from "react";
import { expect, it, vi } from "vitest";
import { WriteBackAppliesTo } from "../../models/WorkTracking/WriteBackMappingDefinition";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../tests/MockApiServiceProvider";
import type { ConnectionsApi } from "./ConnectionsApi";
import {
	useConnectionAdditionalFields,
	useConnectionWriteBackMappings,
} from "./index";

const deferred = <T,>() => {
	let resolve: (value: T) => void = () => {};
	const promise = new Promise<T>((done) => {
		resolve = done;
	});
	return { promise, resolve };
};

const versionOf = (concurrencyToken: string) => ({
	fields: [],
	mappings: [],
	concurrencyToken,
});

type Version = ReturnType<typeof versionOf>;

const theHooks = [
	{
		what: "fields",
		reading: "getAdditionalFields",
		saving: "saveAdditionalFields",
		useHook: (id: number) => {
			const hook = useConnectionAdditionalFields(id);
			return {
				...hook,
				store: () =>
					hook.save({
						fields: [],
						concurrencyToken: "v1",
						startUpdates: false,
					}),
			};
		},
	},
	{
		what: "mappings",
		reading: "getWriteBackMappings",
		saving: "saveWriteBackMappings",
		useHook: (id: number) => {
			const hook = useConnectionWriteBackMappings(id);
			return {
				...hook,
				store: () =>
					hook.save({
						appliesTo: WriteBackAppliesTo.Team,
						save: { mappings: [], concurrencyToken: "v1" },
					}),
			};
		},
	},
];

const open = (
	{ reading, saving, useHook }: (typeof theHooks)[number],
	read: (id: number) => Promise<Version>,
	save: () => Promise<Version>,
) => {
	const connectionsApi = {
		[reading]: vi.fn(read),
		[saving]: vi.fn(save),
	} as unknown as ConnectionsApi;
	const queryClient = new QueryClient();
	return renderHook(({ id }) => useHook(id), {
		initialProps: { id: 1 },
		wrapper: ({ children }: { children: React.ReactNode }) => (
			<QueryClientProvider client={queryClient}>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({ connectionsApi })}
				>
					{children}
				</ApiServiceContext.Provider>
			</QueryClientProvider>
		),
	});
};

it.each(theHooks)(
	"keeps the saved $what when a read that started before the save answers after it",
	async (hook) => {
		const late = deferred<Version>();
		const read = vi
			.fn<(id: number) => Promise<Version>>()
			.mockResolvedValueOnce(versionOf("v1"))
			.mockReturnValueOnce(late.promise);
		const { result } = open(hook, read, async () => versionOf("v2"));
		await waitFor(() => expect(result.current.data).toEqual(versionOf("v1")));
		act(() => result.current.readAgain());
		await waitFor(() => expect(read).toHaveBeenCalledTimes(2));

		await act(async () => {
			await result.current.store();
		});
		await act(async () => late.resolve(versionOf("v1")));

		await waitFor(() => expect(result.current.data).toEqual(versionOf("v2")));
	},
);

it.each(theHooks)(
	"never shows the $what saved on one connection on another",
	async (hook) => {
		const late = deferred<Version>();
		const { result, rerender } = open(
			hook,
			async (id) => versionOf(`of-${id}`),
			() => late.promise,
		);
		await waitFor(() => expect(result.current.data).toBeDefined());
		let saved: Promise<unknown> = Promise.resolve();
		act(() => {
			saved = result.current.store();
		});

		rerender({ id: 2 });
		await waitFor(() => expect(result.current.data).toEqual(versionOf("of-2")));
		await act(async () => {
			late.resolve(versionOf("v2"));
			await saved;
			// The answer reaches the screen a tick after it is remembered.
			await new Promise((done) => setTimeout(done, 10));
		});

		expect(result.current.data).toEqual(versionOf("of-2"));
	},
);
