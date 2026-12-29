import { QueryClient, QueryObserver } from "@tanstack/react-query";
import { describe, expect, it } from "vitest";
import { forgetOnceUnwatched } from "./forgetOnceUnwatched";

const KEY = ["report", 7];

const withAnswer = () => {
	const queryClient = new QueryClient();
	queryClient.setQueryData(KEY, "the report");
	return queryClient;
};

const watch = (queryClient: QueryClient) =>
	new QueryObserver(queryClient, {
		queryKey: KEY,
		enabled: false,
	}).subscribe(() => undefined);

describe("Forgetting the answer for a deleted report", () => {
	it("forgets it at once when nothing shows it", () => {
		const queryClient = withAnswer();

		forgetOnceUnwatched(queryClient, KEY);

		expect(queryClient.getQueryData(KEY)).toBeUndefined();
	});

	it("keeps it while anything still shows it, then forgets it and stops listening", () => {
		const queryClient = withAnswer();
		const leaveThePage = watch(queryClient);
		const closeThePreview = watch(queryClient);

		forgetOnceUnwatched(queryClient, KEY);
		queryClient.setQueryData(["another", 1], "unrelated");
		leaveThePage();

		expect(queryClient.getQueryData(KEY)).toBe("the report");

		closeThePreview();

		expect(queryClient.getQueryData(KEY)).toBeUndefined();
		expect(queryClient.getQueryCache().hasListeners()).toBe(false);
	});

	it("leaves an answer asked under a longer key alone", () => {
		const queryClient = new QueryClient();
		queryClient.setQueryData([...KEY, "notes"], "the notes");

		forgetOnceUnwatched(queryClient, KEY);

		expect(queryClient.getQueryData([...KEY, "notes"])).toBe("the notes");
	});
});
