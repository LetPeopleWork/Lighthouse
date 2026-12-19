import { screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IFeature } from "../../../models/Feature";
import type { ILevel } from "../../../models/Levels/Level";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	aFeatureServiceAnswering,
	aList,
	aRow,
	DefaultTerms,
	stubTheScreenSizeTheGridAsksFor,
} from "../../../tests/FeatureListTestKit";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockOptionalFeatureService,
	createMockPortfolioService,
	createMockTeamService,
	createMockTerminologyService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import UpperUnitDetail from "./UpperUnitDetail";

const aLevel = (
	level: number,
	ordinal: number,
	itemSingular: string,
	itemPlural: string,
): ILevel => ({
	level,
	ordinal,
	unitSingular: `Unit ${level}`,
	unitPlural: `Units ${level}`,
	itemSingular,
	itemPlural,
	unitCount: 1,
});

const LEVELS: ILevel[] = [
	aLevel(1, 1, "Work Item", "Work Items"),
	aLevel(2, 2, "Epic", "Epics"),
	aLevel(3, 3, "Initiative", "Initiatives"),
	aLevel(10, 4, "Theme", "Themes"),
];

const termsAnswer = Object.entries(DefaultTerms).map(([key, value], index) => ({
	id: index + 1,
	key,
	defaultValue: value,
	description: "",
	value,
}));

const openTheItemsTabOfAUnitOnLevel = (
	level: number,
	levels: () => Promise<ILevel[]>,
	rows: IFeature[] = [aRow(1, "ST-1", "Grow")],
) => {
	const portfolioService = createMockPortfolioService();
	const unit = Object.assign(new Portfolio(), { id: 9, name: "Strategy" });
	const services = createMockApiServiceContext({
		portfolioService,
		teamService: createMockTeamService(),
		licensingService: createMockLicensingService(),
		optionalFeatureService: createMockOptionalFeatureService(),
		updateSubscriptionService: createMockUpdateSubscriptionService(),
		terminologyService: {
			...createMockTerminologyService(),
			getAllTerminology: vi.fn().mockResolvedValue(termsAnswer),
		},
		featureService: aFeatureServiceAnswering(Promise.resolve(aList(rows))),
		levelService: { getLevels: vi.fn().mockImplementation(levels) },
	});
	services.unitService.getUnit = vi.fn().mockResolvedValue(unit);
	services.unitService.getUnitSettings = vi
		.fn()
		.mockResolvedValue({ id: 9, name: "Strategy", workItemTypes: [] });

	render(
		<ApiServiceContext.Provider value={services}>
			<TerminologyProvider>
				<MemoryRouter initialEntries={[`/levels/${level}/units/9/features`]}>
					<Routes>
						<Route
							path="/levels/:level/units/:unit/:tab"
							element={<UpperUnitDetail />}
						/>
					</Routes>
				</MemoryRouter>
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);
};

const expectTheItemsTabToSpeak = async (singular: string, plural: string) => {
	await waitFor(() => {
		expect(screen.getByRole("tab", { name: plural })).toBeInTheDocument();
	});
	expect(await screen.findByPlaceholderText(`Search ${plural}`)).toBeVisible();
	expect(
		await screen.findByRole("columnheader", { name: `${singular} Name` }),
	).toBeVisible();
	expect(
		screen.getByRole("button", { name: `Refresh ${plural}` }),
	).toBeInTheDocument();
};

const warningsOfTheRowNamed = async (name: string) => {
	const row = await screen.findByRole("row", { name: new RegExp(name) });
	return within(row).getByTestId("warnings").getAttribute("aria-label") ?? "";
};

describe("the items tab of an upper unit", () => {
	beforeEach(() => {
		stubTheScreenSizeTheGridAsksFor();
		localStorage.clear();
	});

	it("speaks the items word of a level 3 unit in its tab, search box, name column and refresh button", async () => {
		openTheItemsTabOfAUnitOnLevel(3, () => Promise.resolve(LEVELS));

		await expectTheItemsTabToSpeak("Initiative", "Initiatives");
	});

	it("speaks the items word of a unit on a higher level the same way", async () => {
		openTheItemsTabOfAUnitOnLevel(10, () => Promise.resolve(LEVELS));

		await expectTheItemsTabToSpeak("Theme", "Themes");
	});

	it("keeps the Feature words while the levels are not yet read", async () => {
		openTheItemsTabOfAUnitOnLevel(3, () => new Promise<ILevel[]>(() => {}));

		await expectTheItemsTabToSpeak("Feature", "Features");
	});

	it("keeps the Feature words when the levels could not be read", async () => {
		openTheItemsTabOfAUnitOnLevel(3, () =>
			Promise.reject(new Error("levels unavailable")),
		);

		await expectTheItemsTabToSpeak("Feature", "Features");
	});

	it.each([
		[3, "Initiative"],
		[10, "Theme"],
	])(
		"says the items word of a level %i unit in the warnings of its rows",
		async (level, singular) => {
			openTheItemsTabOfAUnitOnLevel(level, () => Promise.resolve(LEVELS), [
				aRow(1, "ST-1", "Guessed size", { usesDefaultSize: true }),
				aRow(2, "ST-2", "Fresh idea", { hasNoChildWorkItemsYet: true }),
				Object.assign(aRow(3, "ST-3", "Closed early", { completed: true }), {
					remainingWork: { 1: 3 },
				}),
				Object.assign(aRow(4, "ST-4", "Held up"), {
					dependsOn: [
						{
							referenceId: "ST-9",
							name: "Prerequisite",
							url: null,
							source: "TrackerLink" as const,
							notHonouredReason: null,
							blockerPositionedBelow: true,
							isWithheld: false,
						},
					],
				}),
			]);
			await expectTheItemsTabToSpeak(singular, `${singular}s`);

			expect(
				await warningsOfTheRowNamed("Guessed size"),
				"The default-size warning of a row must name the unit's own items word, never the Feature term.",
			).toBe(
				`No child Work Items were found for this ${singular}. The remaining Work Items displayed are based on the default ${singular} size specified in the advanced project settings.`,
			);
			const childlessWarning = await warningsOfTheRowNamed("Fresh idea");
			expect(
				childlessWarning,
				"The childless-row note must name the unit's own items word, never the Feature term.",
			).toContain(
				`No child Work Items yet for this ${singular}. It counts as 0`,
			);
			expect(childlessWarning).toContain(`default ${singular} sizing is off`);
			expect(
				await warningsOfTheRowNamed("Closed early"),
				"The done-with-remaining-work warning must name the unit's own items word, never the Feature term.",
			).toBe(
				`This ${singular} is marked as done but still has remaining Work Items. Please verify if all work has been completed.`,
			);
			expect(
				await warningsOfTheRowNamed("Held up"),
				"A dependency warning must name the unit's own items word, never the Feature term.",
			).toBe(
				`This ${singular} depends on Prerequisite, which sits below it in the order.`,
			);
		},
	);
});
