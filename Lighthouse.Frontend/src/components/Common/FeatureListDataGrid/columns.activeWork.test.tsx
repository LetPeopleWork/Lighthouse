import { describe, expect, it } from "vitest";
import type { IFeature } from "../../../models/Feature";
import { createActiveWorkColumn } from "./columns";

const row = { id: 1, referenceId: "INIT-12" } as IFeature;
const team = { id: 3, name: "Team Meridian" };

describe("createActiveWorkColumn", () => {
	it("sorts and filters as a yes-or-no column", () => {
		expect(createActiveWorkColumn(() => []).type).toBe("boolean");
	});

	it("is active when a readable Team is at work on the item", () => {
		const column = createActiveWorkColumn(() => [team]);

		expect(column.valueGetter?.(undefined, row)).toBe(true);
	});

	it("is active when only Teams the reader may not read are at work on the item", () => {
		const column = createActiveWorkColumn(
			() => [],
			() => true,
		);

		expect(column.valueGetter?.(undefined, row)).toBe(true);
	});

	it("is not active when no Team is at work, and says no without being asked about hidden Teams", () => {
		const column = createActiveWorkColumn(() => []);

		expect(column.valueGetter?.(undefined, row)).toBe(false);
	});
});
