import type { APIRequestContext } from "@playwright/test";
import { expect, testWithDemoData } from "../../fixutres/LighthouseFixture";
import type { OverviewPage } from "../../models/overview/OverviewPage";

// Premium scenario: a third level needs a Premium licence, which CI uploads before Playwright runs.
const DEPENDENCIES_SCENARIO_ID = 12;
const testWithDependencies = testWithDemoData(DEPENDENCIES_SCENARIO_ID);

const UPPER_UNIT_NAME = "Project Ocean Explorer";
const PROGRAM_NAME = "Digital Ocean Program";
const PROGRAM_ITEM_TYPE = "Change";

/** Adds the Programs through the one Add button above the Levels table, then reads the number the level was given. */
const addTheProgramsOnTop = async (
	overviewPage: OverviewPage,
	request: APIRequestContext,
): Promise<number> => {
	await overviewPage.lighthousePage.open();
	const settingsPage = await overviewPage.lighthousePage.goToSettings();
	const structureAndTerms = await settingsPage.goToStructureAndTerms();
	await structureAndTerms.waitUntilLevelsAreShown();
	await structureAndTerms.addLevelOnTop({
		unitSingular: "Program",
		unitPlural: "Programs",
		itemSingular: "Change",
		itemPlural: "Changes",
	});
	await expect
		.poll(() => structureAndTerms.unitPluralsTopFirst())
		.toEqual(["Programs", "Portfolios", "Teams"]);

	const levels = await (await request.get("/api/latest/levels")).json();
	return levels.find(
		(held: { unitPlural: string }) => held.unitPlural === "Programs",
	).level;
};

/** Ticks a type for the new level on a connection, as the connection's mapping editor does; a new level starts with none. */
const tickATypeForTheLevel = async (
	request: APIRequestContext,
	connectionId: number,
	level: number,
): Promise<void> => {
	const mapping = await (
		await request.get(`/api/latest/connection-mappings/${connectionId}`)
	).json();
	const response = await request.post(
		`/api/latest/connection-mappings/${connectionId}/levels/${level}/types`,
		{ data: { type: PROGRAM_ITEM_TYPE, version: mapping.version } },
	);
	expect(
		response.ok(),
		`ticking ${PROGRAM_ITEM_TYPE} for level ${level} answered ${response.status()}`,
	).toBe(true);
};

/** Creates a Program on the connection and query of the given upper unit, reading the type its level ticks, as the create page would set it up. */
const createAProgramLike = async (
	request: APIRequestContext,
	level: number,
	upperUnitId: number,
): Promise<number> => {
	const settings = await (
		await request.get(`/api/latest/levels/2/units/${upperUnitId}/settings`)
	).json();
	await tickATypeForTheLevel(
		request,
		settings.workTrackingSystemConnectionId,
		level,
	);
	const response = await request.post(`/api/latest/levels/${level}/units`, {
		data: {
			...settings,
			id: 0,
			name: PROGRAM_NAME,
			workItemTypes: [PROGRAM_ITEM_TYPE],
		},
	});
	expect(
		response.ok(),
		`creating a unit on level ${level} answered ${response.status()}`,
	).toBe(true);
	return (await response.json()).id;
};

const nameOfConnectionOf = async (
	request: APIRequestContext,
	upperUnitId: number,
): Promise<string> => {
	const settings = await (
		await request.get(`/api/latest/levels/2/units/${upperUnitId}/settings`)
	).json();
	const connections = await (
		await request.get("/api/latest/worktrackingsystemconnections")
	).json();
	return connections.find(
		(connection: { id: number }) =>
			connection.id === settings.workTrackingSystemConnectionId,
	).name;
};

const removeThePrograms = async (
	request: APIRequestContext,
	level: number,
	program: number | undefined,
): Promise<void> => {
	if (program !== undefined) {
		await request.delete(`/api/latest/levels/${level}/units/${program}`);
	}
	await request.delete(`/api/latest/levels/${level}`);
};

testWithDependencies(
	"a unit created on a third level shows in its own table on the Overview and opens its page",
	async ({ testData, overviewPage, request }) => {
		const upperUnit = testData.portfolios.find(
			(candidate) => candidate.name === UPPER_UNIT_NAME,
		);
		if (!upperUnit) {
			throw new Error(`Demo scenario did not seed ${UPPER_UNIT_NAME}`);
		}

		const level = await addTheProgramsOnTop(overviewPage, request);
		let program: number | undefined;
		try {
			program = await createAProgramLike(request, level, upperUnit.id);

			await overviewPage.lighthousePage.open();
			const titles = await overviewPage.levelTableTitles();
			expect(titles.slice(0, 3)).toEqual(["Programs", "Portfolios", "Teams"]);
			await expect(overviewPage.addButtonOfLevel("Programs")).toBeVisible();

			const wizard = await overviewPage.addNewUnitOfLevel("Programs");
			await wizard.selectWorkTrackingSystem(
				await nameOfConnectionOf(request, upperUnit.id),
			);
			await wizard.goToConfigureStep();
			expect(
				await wizard.offeredWorkItemTypes(),
				"the create form on the third level offers the type mapped only on that level",
			).toEqual([PROGRAM_ITEM_TYPE]);
			await overviewPage.lighthousePage.open();

			const unitPage = await overviewPage.openUnitOfLevel(PROGRAM_NAME);
			await expect(unitPage).toHaveURL(
				new RegExp(`/levels/${level}/units/${program}`),
			);
			await expect(unitPage.getByText(PROGRAM_NAME).first()).toBeVisible();
		} finally {
			await removeThePrograms(request, level, program);
		}
	},
);
