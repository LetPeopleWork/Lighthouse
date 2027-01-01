import { readdirSync, readFileSync } from "node:fs";
import { dirname, join, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

const frontendRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..");

/** Where the level right above the Teams may be named, each with the reason it is tied to that place. */
const PLACES_TIED_TO_THE_LEVEL_ABOVE_THE_TEAMS: Record<string, string> = {
	"src/models/Mapping/UnitLevel.ts": "defines the constant",
	"src/modules/organisation/LevelsApi.ts":
		"the default when a caller omits a level",
	"src/App.tsx": "the legacy /portfolios route",
	"src/modules/reports/unit/print/reportPrintRoutes.tsx":
		"the legacy /print/portfolios report route",
	"src/models/Units/unitAddress.ts":
		"the level of the legacy portfolios collection",
	"src/hooks/useUnitLists.ts":
		"the level whose items hold each Team's work, read by license counts and API-key scopes",
	"src/components/Common/OnboardingStepper/OnboardingStepper.tsx":
		"the step that adds the level above the Teams",
	"src/pages/Overview/OverviewDashboard.tsx":
		"the fallback while the levels are not read yet",
	"src/pages/Teams/Detail/LeafUnitFeatureList.tsx":
		"a Team's work is held by items of the level right above the Teams",
	"src/components/Common/FeatureListDataGrid/FeatureMoveMenu.tsx":
		"an item no unit holds is only listed on a leaf unit's page, so it sits right above it",
	"src/hooks/useLicenseRestrictions.ts":
		"a free license has its own limit for the level right above the leaf units",
};

const NAMES_THE_LEVEL = /\bLEVEL_ABOVE_THE_LEAF_UNITS\b/;

const isProductionSource = (path: string): boolean => {
	const name = path.split("/").pop() ?? "";
	return (
		/\.tsx?$/.test(name) &&
		!/\.test\.tsx?$/.test(name) &&
		!name.endsWith(".d.ts") &&
		!/TestKit|Fixture/.test(name) &&
		!path.startsWith("src/tests/")
	);
};

const filesNamingTheLevel = (): string[] => {
	const found: string[] = [];
	const walk = (folder: string): void => {
		for (const entry of readdirSync(folder, { withFileTypes: true })) {
			const full = join(folder, entry.name);
			if (entry.isDirectory()) {
				walk(full);
				continue;
			}
			const path = relative(frontendRoot, full).replaceAll("\\", "/");
			if (
				entry.isFile() &&
				isProductionSource(path) &&
				NAMES_THE_LEVEL.test(readFileSync(full, "utf8"))
			) {
				found.push(path);
			}
		}
	};
	walk(join(frontendRoot, "src"));
	return found.sort((a, b) => a.localeCompare(b));
};

describe("where the frontend names the level right above the Teams", () => {
	it("names it only in the places tied to it, and lists no place that no longer names it", () => {
		const naming = filesNamingTheLevel();
		const allowed = Object.keys(PLACES_TIED_TO_THE_LEVEL_ABOVE_THE_TEAMS);

		const untied = naming.filter((path) => !allowed.includes(path));
		const stale = allowed.filter((path) => !naming.includes(path));

		expect(
			untied,
			`WHAT: ${untied.length} source files name the level right above the Teams outside the listed places: ${untied.join(", ")}. WHY: a form or page on any upper level reads its own level; only a rule tied to the level right above the Teams may name it. HOW: take the unit's level from the page instead, or add the file to the list with the reason it is tied to that place.`,
		).toEqual([]);
		expect(
			stale,
			`WHAT: ${stale.join(", ")} no longer name the level right above the Teams. WHY: a stale entry hides a later pinned level. HOW: remove the entry from the list.`,
		).toEqual([]);
	});
});
