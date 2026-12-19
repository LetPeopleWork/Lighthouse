import { describe, expect, it } from "vitest";
import {
	accessLabelsFor,
	accessLabelToWireRole,
	type IScopeRow,
	scopeTypeChoice,
	scopeTypeValueOf,
	wireRoleToAccessLabel,
} from "./ScopeRowList";

const SYSTEM_ROW: IScopeRow = { scopeType: "System" };
const PROGRAM_ROW: IScopeRow = { scopeType: "Portfolio", level: 3 };
const SQUAD_ROW: IScopeRow = { scopeType: "Team", level: 1 };
const NOTHING_CHOSEN: IScopeRow = {};

describe("A scope row of the API key scope picker", () => {
	it("shows its scope type as the level of its unit, as System, or as nothing chosen yet", () => {
		expect(scopeTypeValueOf(PROGRAM_ROW)).toBe("3");
		expect(scopeTypeValueOf(SYSTEM_ROW)).toBe("System");
		expect(scopeTypeValueOf(NOTHING_CHOSEN)).toBe("");
	});

	it("offers read and write access on a unit, system administration on System, and nothing before a scope type is chosen", () => {
		expect(accessLabelsFor(PROGRAM_ROW)).toEqual([
			"Read access",
			"Write access",
		]);
		expect(accessLabelsFor(SYSTEM_ROW)).toEqual(["System administrator"]);
		expect(accessLabelsFor(NOTHING_CHOSEN)).toEqual([]);
	});

	it("sends read access on a unit of any level as Viewer, write access as UnitAdmin, and system administration as SystemAdmin", () => {
		expect(accessLabelToWireRole("Read access", PROGRAM_ROW)).toBe("Viewer");
		expect(accessLabelToWireRole("Write access", SQUAD_ROW)).toBe("UnitAdmin");
		expect(accessLabelToWireRole("System administrator", SYSTEM_ROW)).toBe(
			"SystemAdmin",
		);
	});

	it("sends no role for an access the row's scope type does not offer", () => {
		expect(
			accessLabelToWireRole("System administrator", PROGRAM_ROW),
		).toBeUndefined();
		expect(accessLabelToWireRole("Read access", SYSTEM_ROW)).toBeUndefined();
		expect(
			accessLabelToWireRole("Write access", NOTHING_CHOSEN),
		).toBeUndefined();
	});

	it.each(["UnitAdmin", "TeamAdmin", "PortfolioAdmin"] as const)(
		"shows a %s scope as write access",
		(role) => {
			expect(wireRoleToAccessLabel(role)).toBe("Write access");
		},
	);

	it("shows a Viewer scope as read access, a SystemAdmin scope as system administration, and no role as nothing", () => {
		expect(wireRoleToAccessLabel("Viewer")).toBe("Read access");
		expect(wireRoleToAccessLabel("SystemAdmin")).toBe("System administrator");
		expect(wireRoleToAccessLabel(undefined)).toBe("");
	});

	it("choosing System clears the level, and choosing a level names the unit's kind beside it", () => {
		expect(scopeTypeChoice("System")).toStrictEqual({
			scopeType: "System",
			level: undefined,
		});
		expect(scopeTypeChoice("1")).toStrictEqual({ scopeType: "Team", level: 1 });
		expect(scopeTypeChoice("3")).toStrictEqual({
			scopeType: "Portfolio",
			level: 3,
		});
	});
});
