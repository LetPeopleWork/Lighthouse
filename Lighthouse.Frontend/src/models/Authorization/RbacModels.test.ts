import { describe, expect, it } from "vitest";
import { asUnitRole } from "./RbacModels";

describe("A unit role as the server sends it", () => {
	it.each(["UnitAdmin", "TeamAdmin", "PortfolioAdmin"] as const)(
		"reads %s as the admin of the unit",
		(role) => {
			expect(asUnitRole(role)).toBe("UnitAdmin");
		},
	);

	it("reads Viewer as a viewer of the unit", () => {
		expect(asUnitRole("Viewer")).toBe("Viewer");
	});
});
