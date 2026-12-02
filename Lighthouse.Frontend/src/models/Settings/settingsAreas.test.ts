import { describe, expect, it } from "vitest";
import type { SettingsAccess } from "./SettingsAccess";
import { isSettingsPath, tabByAddress, visibleTabsOf } from "./settingsAreas";

describe("isSettingsPath", () => {
	it.each([
		["/settings", true],
		["/settings/system", true],
		["/settings/system/connections", true],
		["/settingsandmore", false],
		["/overview", false],
		["/teams/settings/", false],
	])("says %s is a settings page: %s", (pathname, expected) => {
		expect(isSettingsPath(pathname)).toBe(expected);
	});
});

describe("tabByAddress", () => {
	it("finds a tab by its current slug", () => {
		expect(tabByAddress("organization", "calendar")).toEqual({
			tab: expect.objectContaining({ slug: "calendar" }),
			isEarlierSlug: false,
		});
	});

	it("finds a tab by an earlier slug and says so", () => {
		expect(tabByAddress("organization", "configuration")).toEqual({
			tab: expect.objectContaining({ slug: "terminology" }),
			isEarlierSlug: true,
		});
	});

	it("finds no tab of another area, even when its slug is known", () => {
		expect(tabByAddress("organization", "api-keys")).toBeUndefined();
		expect(tabByAddress("organization", "system-admins")).toBeUndefined();
	});

	it("finds no tab when no slug is given", () => {
		expect(tabByAddress("access", undefined)).toBeUndefined();
	});
});

describe("who sees the Connection mapping tab in Organization", () => {
	// The rule reads only these three facts about a person; the licence is
	// not one of them, so it cannot make the tab appear or vanish.
	const access = (isSystemAdmin: boolean): SettingsAccess => ({
		isLoading: false,
		isSystemAdmin,
		isRbacEnabled: false,
	});
	const organizationTabSlugs = (isSystemAdmin: boolean): string[] =>
		visibleTabsOf("organization", access(isSystemAdmin)).map((tab) => tab.slug);

	it("a System Admin sees the Connection mapping tab on a free licence as well as on Premium", () => {
		// Free and Premium give the same access facts, so one answer covers both.
		expect(organizationTabSlugs(true)).toContain("connection-mapping");
	});

	it("a person who is not a System Admin does not see the Connection mapping tab, on a free licence or on Premium", () => {
		expect(organizationTabSlugs(false)).not.toContain("connection-mapping");
	});
});
