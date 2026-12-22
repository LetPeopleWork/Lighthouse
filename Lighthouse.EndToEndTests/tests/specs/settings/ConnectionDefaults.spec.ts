import { expect, test } from "../../fixutres/LighthouseFixture";
import {
	loadDemoScenario,
	waitForBackgroundUpdates,
} from "../../helpers/api/demo";
import { followTheConnectionsFeatureOwnerField } from "../../helpers/api/portfolios";
import { followTheConnectionsEstimation } from "../../helpers/api/teams";

const DEMO_SCENARIO_ID = 0;
const DEMO_CONNECTION = "Demo Data CSV Connector";
const THE_DEMO_TEAM = "Team Zenith";
const THE_DEMO_PORTFOLIO = "Project Apollo";
// The only Additional Field the CSV demo connection defines.
const A_FIELD_OF_THE_CONNECTION = "Story Points";

test("an admin sets the Teams' Estimation once on its level and a Team that follows it shows it", async ({
	request,
	overviewPage,
}) => {
	await loadDemoScenario(request, DEMO_SCENARIO_ID);
	await waitForBackgroundUpdates(request);
	await followTheConnectionsEstimation(request, THE_DEMO_TEAM);

	const overview = await overviewPage.lighthousePage.open();
	const settingsPage = await overview.lighthousePage.goToSettings();
	const mapping = await settingsPage.goToConnectionMapping();
	await mapping.openConnection(DEMO_CONNECTION);
	await expect(mapping.levelDefaults("Team")).toBeVisible();
	await mapping.setTheTeamsEstimationDefault("Story Points", "Points");
	const afterTheSave = await mapping.saveLevelDefaultAnswering(
		"Team",
		"Change the Estimation default?",
	);

	const team = await afterTheSave.goToTeam(THE_DEMO_TEAM);
	const settings = await team.editTeam();
	await settings.openEstimationSettings();

	await expect(settings.estimationFieldCombobox).toHaveText(
		"Level default (Story Points, Points)",
	);
});

test("an admin sets the Portfolios' Feature Owner Field once on its level and a Portfolio that follows it shows it", async ({
	request,
	overviewPage,
}) => {
	await loadDemoScenario(request, DEMO_SCENARIO_ID);
	await waitForBackgroundUpdates(request);
	await followTheConnectionsFeatureOwnerField(request, THE_DEMO_PORTFOLIO);

	const overview = await overviewPage.lighthousePage.open();
	const settingsPage = await overview.lighthousePage.goToSettings();
	const mapping = await settingsPage.goToConnectionMapping();
	await mapping.openConnection(DEMO_CONNECTION);
	await mapping.setThePortfoliosFeatureOwnerFieldDefault(
		A_FIELD_OF_THE_CONNECTION,
	);
	const afterTheSave = await mapping.saveLevelDefaultAnswering(
		"Portfolio",
		"Update the Portfolios that follow this default?",
		"Save only",
	);

	const portfolio = await afterTheSave.goToPortfolio(THE_DEMO_PORTFOLIO);
	const settings = await portfolio.editPortfolio();
	await settings.openOwnershipSettings();

	await expect(settings.featureOwnerFieldCombobox).toHaveText(
		`Level default (${A_FIELD_OF_THE_CONNECTION})`,
	);
});
