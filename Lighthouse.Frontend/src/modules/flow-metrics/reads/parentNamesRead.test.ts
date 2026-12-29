import { describe, expect, it, vi } from "vitest";
import type { IFeature } from "../../../models/Feature";
import { january, leafUnit } from "../../../tests/flowMetricsHarness";
import { parentNamesRead } from "./parentNamesRead";

const parent = (referenceId: string, name: string) =>
	({ referenceId, name }) as IFeature;

describe("The read of the names of the parents", () => {
	it("asks for exactly these parents and names each by its reference", async () => {
		const getFeaturesByReferences = vi.fn(async () => [
			parent("PAY-1", "Payments"),
			parent("PAY-2", "Refunds"),
		]);
		const read = parentNamesRead({ getFeaturesByReferences }, [
			"PAY-1",
			"PAY-2",
			"PAY-3",
		]);

		const names = await read.live(leafUnit, january).queryFn();

		expect(getFeaturesByReferences).toHaveBeenCalledExactlyOnceWith([
			"PAY-1",
			"PAY-2",
			"PAY-3",
		]);
		expect([...names]).toEqual([
			["PAY-1", "Payments"],
			["PAY-2", "Refunds"],
		]);
	});

	it("keeps the names of other parents under a question of their own", () => {
		const service = { getFeaturesByReferences: async () => [] };
		const keyOf = (...references: string[]) =>
			parentNamesRead(service, references).live(leafUnit, january).queryKey;

		expect(keyOf("PAY-1")).toEqual(keyOf("PAY-1"));
		expect(keyOf("PAY-1")).not.toEqual(keyOf("PAY-2"));
	});
});
