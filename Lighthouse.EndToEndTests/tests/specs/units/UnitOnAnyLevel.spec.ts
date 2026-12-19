import type { APIRequestContext } from "@playwright/test";
import {
	expect,
	testWithData,
	testWithDemoData,
} from "../../fixutres/LighthouseFixture";
import type { OverviewPage } from "../../models/overview/OverviewPage";
import { PortfolioDetailPage } from "../../models/portfolios/PortfolioDetailPage";
import type { ReportOwnerName } from "../../models/reports/AllReportsPage";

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

const PROGRAM_REPORT_NAME = "Digital Ocean Program review";
const THE_PROGRAM: ReportOwnerName = { name: PROGRAM_NAME, kind: "Program" };

const reportIdIn = (url: string): number | undefined => {
	const match = /\/reports\/(\d+)$/.exec(url);
	return match ? Number(match[1]) : undefined;
};

testWithDependencies(
	"a report created on a unit of a third level opens on that unit and is listed on the Reports page",
	async ({ testData, overviewPage, request }) => {
		const upperUnit = testData.portfolios.find(
			(candidate) => candidate.name === UPPER_UNIT_NAME,
		);
		if (!upperUnit) {
			throw new Error(`Demo scenario did not seed ${UPPER_UNIT_NAME}`);
		}

		const level = await addTheProgramsOnTop(overviewPage, request);
		let program: number | undefined;
		let report: number | undefined;
		try {
			program = await createAProgramLike(request, level, upperUnit.id);
			await overviewPage.lighthousePage.open();
			const unitPage = new PortfolioDetailPage(
				await overviewPage.openUnitOfLevel(PROGRAM_NAME),
			);
			const reportsTab = await unitPage.goToReports();

			const created = await reportsTab.createReport({
				name: PROGRAM_REPORT_NAME,
			});
			report = reportIdIn(unitPage.page.url());
			await expect(
				unitPage.page,
				"the new report opens on the Program's own level and number",
			).toHaveURL(
				new RegExp(`/levels/${level}/units/${program}/reports/\\d+$`),
			);
			expect(await created.readName()).toBe(PROGRAM_REPORT_NAME);

			const allReports = await overviewPage.lighthousePage.goToReports();
			await expect(
				allReports.rowOf(PROGRAM_REPORT_NAME, THE_PROGRAM),
				"the Reports page lists the Program's report with the Program as its owner",
			).toBeVisible();
			await allReports.open(PROGRAM_REPORT_NAME, THE_PROGRAM);
			await expect(unitPage.page).toHaveURL(
				new RegExp(`/levels/${level}/units/${program}/reports/${report}$`),
			);
		} finally {
			if (program !== undefined && report !== undefined) {
				await request.delete(
					`/api/latest/levels/${level}/units/${program}/reports/${report}`,
				);
			}
			await removeThePrograms(request, level, program);
		}
	},
);

const ADO_TYPE_ABOVE_EPIC = "Initiatives";
const ADO_UNIT_NAME = "Initiatives Overview";
const EDITED_UNIT_NAME = "Initiatives Overview Edited";

testWithData(
	"a unit saved on a third level reads the type mapped only on that level from Azure DevOps",
	async ({ testData, overviewPage, request }) => {
		const connection = testData.connections[0];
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
		const level = levels.find(
			(held: { unitPlural: string }) => held.unitPlural === "Programs",
		).level;
		let program: number | undefined;
		try {
			const mapping = await settingsPage.goToConnectionMapping();
			await mapping.openConnection(connection.name);
			// An admin-set Portfolio level refuses a type it does not list, as a real organisation's does; an untouched one would accept anything.
			await mapping.addType("Portfolio", "Feature");
			await mapping.addType("Program", ADO_TYPE_ABOVE_EPIC);

			await overviewPage.lighthousePage.open();
			const wizard = await overviewPage.addNewUnitOfLevel("Programs");
			await wizard.selectWorkTrackingSystem(connection.name);
			await wizard.goToConfigureStep();
			await wizard.setDataRetrievalValue(
				'[System.TeamProject] = "Lighthouse"',
				"Query",
			);
			await wizard.selectWorkItemTypes([ADO_TYPE_ABOVE_EPIC]);
			await wizard.addState("New", "To Do");
			await wizard.addState("Active", "Doing");
			await wizard.addState("Closed", "Done");
			await wizard.goToNextStep();
			await wizard.setUnitName(ADO_UNIT_NAME);
			await wizard.create((page) => page);

			await wizard.page.waitForURL(/\/levels\/\d+\/units\/\d+/);
			const match = /\/levels\/(\d+)\/units\/(\d+)/.exec(wizard.page.url());
			program = Number(match?.[2]);
			expect(Number(match?.[1])).toBe(level);
			await expect(wizard.page.getByText(ADO_UNIT_NAME).first()).toBeVisible();
			await expect(
				wizard.page.getByTestId("portfolio-no-access-alert"),
			).toBeHidden();

			const unitPage = new PortfolioDetailPage(wizard.page);
			const settings = await unitPage.editPortfolio();
			await expect(unitPage.settingsMappedTypes).toBeVisible();
			const [stored] = await Promise.all([
				wizard.page.waitForResponse(
					(response) =>
						response.request().method() === "PUT" &&
						/\/levels\/\d+\/units\/\d+$/.test(response.url()),
				),
				settings.setName(EDITED_UNIT_NAME),
			]);
			expect(stored.status()).toBe(200);
			await expect(wizard.page.getByText("All changes saved")).toBeVisible();
			await expect(
				wizard.page.getByText(/is not on the .+ level of/),
			).toBeHidden();
		} finally {
			await removeThePrograms(request, level, program);
		}
	},
);
