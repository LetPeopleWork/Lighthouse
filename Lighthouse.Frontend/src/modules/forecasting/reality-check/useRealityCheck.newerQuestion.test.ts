import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { useRealityCheck } from "./useRealityCheck";

type Sent = {
	readonly answer: (result: unknown) => void;
	readonly fail: (reason: unknown) => void;
};

const server = vi.hoisted(() => ({ ask: vi.fn(), report: vi.fn() }));

vi.mock("../reads/realityCheckRead", () => ({ askRealityCheck: server.ask }));
vi.mock("../../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => server.report,
}));

let sent: Sent[] = [];

beforeEach(() => {
	sent = [];
	server.report.mockReset();
	server.ask.mockReset();
	server.ask.mockImplementation(
		() =>
			new Promise((answer, fail) => {
				sent.push({ answer, fail });
			}),
	);
});

const first = { unit: 42, filter: true as boolean | undefined };

/** Asks, closes the dialog while the run goes on, and asks again with the second question. */
const reopenedWith = async (second: typeof first) => {
	const hook = renderHook(({ unit, filter }) => useRealityCheck(unit, filter), {
		initialProps: first,
	});
	await act(async () => hook.result.current.openAndRun());
	act(() => hook.result.current.close());
	hook.rerender(second);
	await act(async () => hook.result.current.openAndRun());
	return hook.result;
};

const settle = (step: () => void) => act(async () => step());
const older = { which: "older" };
const newer = { which: "newer" };
const theNewerAnswer = { state: "answered", result: newer };

describe.each([
	["another filter choice", { unit: 42, filter: false }],
	["another unit", { unit: 43, filter: true }],
])("A reality check reopened with %s while it runs", (_what, second) => {
	it("asks at once and keeps the newer answer when the older one comes last", async () => {
		const check = await reopenedWith(second);
		expect(sent).toHaveLength(2);

		await settle(() => sent[1].answer(newer));
		await settle(() => sent[0].answer(older));

		expect(check.current.run).toEqual(theNewerAnswer);
		expect(server.report).toHaveBeenCalledTimes(1);
	});

	it("goes on waiting for the newer answer when the older one comes first", async () => {
		const check = await reopenedWith(second);

		await settle(() => sent[0].answer(older));
		expect(check.current.run).toEqual({ state: "running" });
		expect(server.report).not.toHaveBeenCalled();
		await settle(() => check.current.startCheck());
		expect(sent).toHaveLength(2);

		await settle(() => sent[1].answer(newer));
		expect(check.current.run).toEqual(theNewerAnswer);
		expect(server.report).toHaveBeenCalledTimes(1);
	});

	it("tells nothing of the older run's failure, before or after the newer answer", async () => {
		const check = await reopenedWith(second);
		await settle(() => sent[0].fail(new Error("gone")));
		expect(check.current.run).toEqual({ state: "running" });

		const again = await reopenedWith(second);
		await settle(() => sent[3].answer(newer));
		await settle(() => sent[2].fail(new Error("gone")));
		expect(again.current.run).toEqual(theNewerAnswer);
	});
});
