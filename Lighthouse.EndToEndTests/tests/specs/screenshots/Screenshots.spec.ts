import {
	expect,
	test,
	testWithDemoData,
} from "../../fixutres/LighthouseFixture";
import {
	addMappedType,
	removeMappedType,
} from "../../helpers/api/connectionMappings";
import { removeUpperLevelsAddedOnTop } from "../../helpers/api/levels";
import { createPortfolio } from "../../helpers/api/portfolios";
import {
	createTeam,
	deleteTeam,
	followTheConnectionsEstimation,
	keepHistoryFor,
} from "../../helpers/api/teams";
import {
	createJiraConnection,
	createLinearConnection,
	duplicateConnection,
} from "../../helpers/api/workTrackingSystemConnections";
import { formatLocalDate } from "../../helpers/dates";
import {
	takeDialogScreenshot,
	takeDialogScreenshot as takeElementScreenshot,
	takePageScreenshot,
} from "../../helpers/screenshots";
import { CumulativeStateTimeChart } from "../../models/metrics/CumulativeStateTimeChart";
import { CycleTimeScatterPlotChart } from "../../models/metrics/CycleTimeScatterPlotChart";
import { CycleTimesEditor } from "../../models/metrics/CycleTimesEditor";
import {
	CumulativeChartFlowEfficiency,
	FlowEfficiencyOverviewTile,
} from "../../models/metrics/FlowEfficiencyWidget";
import {
	BlockedRuleConfigEditor,
	CycleTimePercentilesWidget,
	MetricsCategories,
	MetricsDateRange,
	MetricsWidgetNames,
	WorkItemAgePercentilesCard,
	WorkItemAgingReferenceLineSelector,
} from "../../models/metrics/MetricsPage";
import {
	PBC_LIMIT_LINES,
	PbcOverTimeWidget,
} from "../../models/metrics/PbcOverTimeWidget";
import {
	PERCENTILE_LINES,
	PercentilesOverTimeWidget,
} from "../../models/metrics/PercentilesOverTimeWidget";
import { WaitStatesEditor } from "../../models/metrics/WaitStatesEditor";
import { WithinSleOverTimeWidget } from "../../models/metrics/WithinSleOverTimeWidget";
import { WithinSleWidget } from "../../models/metrics/WithinSleWidget";
import { WorkItemAgingChart } from "../../models/metrics/WorkItemAgingChart";
import { DeliveryMetricsTab } from "../../models/portfolios/Deliveries/DeliveryMetricsTab";
import { DeliveryTimelineTab } from "../../models/portfolios/Deliveries/DeliveryTimelineTab";
import { PortfolioDetailPage } from "../../models/portfolios/PortfolioDetailPage";
import type { ReportOwnerName } from "../../models/reports/AllReportsPage";

const DEMO_SCENARIO_ID = 0;
const testWithDemo = testWithDemoData(DEMO_SCENARIO_ID);

/** The progress bars grow into place; a picture taken earlier shows less progress than their text says. */
const PROGRESS_BARS_SETTLED_MS = 2_000;

test("Take @screenshot of empty overview page", async ({ overviewPage }) => {
	await expect(overviewPage.levelsSentence).toBeVisible();
	await expect(overviewPage.teamsOnlyQuestion).toBeVisible();

	await takePageScreenshot(overviewPage.page, "installation/landingpage.png");
});

test("Take @screenshot of the Settings menu", async ({ overviewPage }) => {
	const menu = await overviewPage.lightHousePage.openSettingsMenu();
	await expect(menu.getByRole("menuitem")).toHaveCount(3);

	await takePageScreenshot(overviewPage.page, "settings/settingsmenu.png");
});

test("Take @screenshot of licensing", async ({ overviewPage }) => {
	await overviewPage.lightHousePage.showLicenseTooltip();

	// Get the bounding box of the toolbar
	const toolbarBoundingBox = await overviewPage.toolbar.boundingBox();
	if (toolbarBoundingBox) {
		// Calculate the right third of the toolbar
		const rightThirdWidth = toolbarBoundingBox.width / 3;
		const rightThirdX =
			toolbarBoundingBox.x + (toolbarBoundingBox.width * 2) / 3;

		// Take screenshot of only the right third of the toolbar
		await overviewPage.page.screenshot({
			path: `${require("../../helpers/folderPaths").getPathToDocsAssetsFolder()}/licensing/toolbar.png`,
			clip: {
				x: rightThirdX,
				y: toolbarBoundingBox.y,
				width: rightThirdWidth,
				height: toolbarBoundingBox.height,
			},
		});
	}

	const licensingPopover =
		await overviewPage.lightHousePage.showLicensingInformation();

	await takeElementScreenshot(
		licensingPopover,
		"licensing/licenseinformation.png",
	);
});

test("Take @screenshot of the demo data settings page", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const demoDataPage = await settingsPage.goToDemoData();
	await takePageScreenshot(demoDataPage.page, "settings/demodata.png");
});

test("Take @screenshot of the license settings tab", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const license = await settingsPage.goToLicense();
	await expect(license.panel).toBeVisible();

	await takePageScreenshot(license.page, "settings/license.png");
});

testWithDemo(
	"Take @screenshot of the connections settings tab",
	async ({ testData, overviewPage }) => {
		expect(testData.teams).not.toHaveLength(0);

		await overviewPage.lightHousePage.goToOverview();
		const connections = await overviewPage.lightHousePage.goToConnections();
		await expect(connections.panel).toBeVisible();
		await expect(connections.panel.getByText(DEMO_CONNECTION)).toBeVisible();

		await takePageScreenshot(
			connections.page,
			"settings/worktrackingsystems.png",
		);
	},
);

test("Take @screenshot of the system configuration page", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const structureAndTerms = await settingsPage.goToStructureAndTerms();

	await structureAndTerms.page.evaluate(() => window.scrollTo(0, 0));
	await takePageScreenshot(
		structureAndTerms.page,
		"settings/configuration.png",
	);
	await takeElementScreenshot(
		structureAndTerms.terminologyConfiguration,
		"settings/terminologyConfiguration.png",
	);

	const refreshAndOrdering = await settingsPage.goToRefreshAndOrdering();
	await takeElementScreenshot(
		refreshAndOrdering.dataFreshnessSettings,
		"settings/datafreshnesssettings.png",
	);

	if (await refreshAndOrdering.behaviourSettings.isVisible()) {
		await takeElementScreenshot(
			refreshAndOrdering.behaviourSettings,
			"settings/optionalfeatures.png",
		);
	}
});

test("Take @screenshot of the Structure & terms tab with its Levels box", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const structureAndTerms = await settingsPage.goToStructureAndTerms();
	await structureAndTerms.waitUntilLevelsAreShown();

	await structureAndTerms.page.evaluate(() => window.scrollTo(0, 0));
	await takePageScreenshot(
		structureAndTerms.page,
		"settings/structureandterms.png",
	);
});

test("Take @screenshot of renaming a level", async ({ overviewPage }) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const structureAndTerms = await settingsPage.goToStructureAndTerms();
	await structureAndTerms.waitUntilLevelsAreShown();

	const renameDialog = await structureAndTerms.openRenameLevel(1);
	await takeDialogScreenshot(
		renameDialog.dialog,
		"settings/structure_rename_level.png",
	);
	await renameDialog.cancel();
});

// Scenario 16 adds Programs above the two Portfolios. A third level needs Premium, and it outlives the
// units, so it is taken away again for the tests that follow.
const testWithThreeLevels = testWithDemoData(16).extend({
	testData: async ({ testData, request }, use) => {
		await use(testData);
		await removeUpperLevelsAddedOnTop(request);
	},
});
const PROGRAM = "Program Odyssey";

testWithThreeLevels(
	"Take @screenshot of the Levels box with three levels",
	async ({ testData, overviewPage }) => {
		expect(testData.teams).not.toHaveLength(0);

		const settingsPage = await overviewPage.lightHousePage.goToSettings();
		const structureAndTerms = await settingsPage.goToStructureAndTerms();
		await structureAndTerms.waitUntilLevelsAreShown();
		await expect
			.poll(() => structureAndTerms.unitPluralsTopFirst())
			.toEqual(["Programs", "Portfolios", "Teams"]);

		await takeElementScreenshot(
			structureAndTerms.levelsBox,
			"settings/structure_levels_three.png",
		);
	},
);

testWithThreeLevels(
	"Take @screenshot of the overview with three levels",
	async ({ testData, overviewPage }) => {
		expect(testData.teams).not.toHaveLength(0);

		await overviewPage.lightHousePage.goToOverview();
		await expect
			.poll(() => overviewPage.levelTableTitles())
			.toEqual(["Programs", "Portfolios", "Teams"]);
		for (const unit of [PROGRAM, "Project Orion", "Team Voyager"]) {
			await overviewPage.tableOf(unit).waitUntilReady();
		}

		await takePageScreenshot(
			overviewPage.page,
			"features/overview_threelevels.png",
			3,
		);
	},
);

testWithThreeLevels(
	"Take @screenshot of a Program page with its Active Work and progress per unit below",
	async ({ testData, overviewPage }) => {
		expect(testData.teams).not.toHaveLength(0);

		await overviewPage.lightHousePage.goToOverview();
		const page = await overviewPage.openUnitOfLevel(PROGRAM);
		const program = await new PortfolioDetailPage(
			page,
		).waitUntilFeatureListReady();

		await program.activeWorkIndicators.first().hover();
		await expect(program.activeWorkTooltip).toBeVisible();

		await takePageScreenshot(
			page,
			"features/programdetail.png",
			3,
			PROGRESS_BARS_SETTLED_MS,
		);
	},
);

testWithThreeLevels(
	"Take @screenshot of the connections offered when creating a Program",
	async ({ testData, request, overviewPage }) => {
		expect(testData.teams).not.toHaveLength(0);
		// Jira fills every level and Linear only the first two, so the list shows the one and not the other.
		const jira = await createJiraConnection(request, "Jira Cloud");
		const linear = await createLinearConnection(request, "Linear");

		await overviewPage.lightHousePage.goToOverview();
		const wizard = await overviewPage.addNewUnitOfLevel("Programs");
		await expect(wizard.connectionQuestion).toBeVisible();
		await expect(wizard.connectionChoice(DEMO_CONNECTION)).toBeVisible();
		await expect(wizard.connectionChoice(jira.name)).toBeVisible();
		await expect(wizard.connectionChoice(linear.name)).toBeHidden();

		await takePageScreenshot(
			wizard.page,
			"features/unit_wizard_connections.png",
		);
	},
);

// The mapping of the demo connection, and a second connection of the same tracker kind whose mapping
// differs (Task instead of Bug on the Team level), so Copy mapping from… has something to preview.
const SECOND_DEMO_CONNECTION = "Demo Data CSV Connector 2";

testWithDemo(
	"Take @screenshot of the connection mapping tab",
	async ({ request, testData, overviewPage }) => {
		const [connection] = testData.connections;
		const second = await duplicateConnection(
			request,
			connection.id,
			SECOND_DEMO_CONNECTION,
		);
		await addMappedType(request, second.id, 1, "Task");
		await removeMappedType(request, second.id, 1, "Bug");

		const settingsPage = await overviewPage.lightHousePage.goToSettings();
		const mapping = await settingsPage.goToConnectionMapping();
		await mapping.openConnection(connection.name);
		await mapping.waitUntilFieldsAndWriteBackAreShown();

		await takeElementScreenshot(
			mapping.panel,
			"settings/connectionmapping.png",
		);
	},
);

// Write-back and Additional Fields are offered on Jira and Azure DevOps connections only, and the demo
// data reads CSV, so these two pictures build their own Jira connection.
const JIRA_FIELDS = [
	{ id: 0, reference: "customfield_10201", displayName: "Age in Days" },
	{ id: 0, reference: "customfield_10202", displayName: "Expected Completion" },
];

test("Take @screenshot of the additional fields on Connection mapping", async ({
	request,
	overviewPage,
}) => {
	const connection = await createJiraConnection(
		request,
		"Jira Cloud",
		JIRA_FIELDS,
	);

	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const mapping = await settingsPage.goToConnectionMapping();
	await mapping.openConnection(connection.name);
	await mapping.waitUntilFieldsAndWriteBackAreShown();
	await expect(
		mapping.additionalFields.getByText("Expected Completion", { exact: true }),
	).toBeVisible();

	await takeElementScreenshot(
		mapping.additionalFields,
		"settings/connectionmapping_additionalfields.png",
	);
});

test("Take @screenshot of write-back under a level on Connection mapping", async ({
	request,
	overviewPage,
}) => {
	const connection = await createJiraConnection(
		request,
		"Jira Cloud",
		JIRA_FIELDS,
	);

	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const mapping = await settingsPage.goToConnectionMapping();
	await mapping.openConnection(connection.name);
	await mapping.waitUntilFieldsAndWriteBackAreShown();
	await mapping.addWriteBack(
		"Portfolio",
		"Expected Completion",
		"Forecasted Completion (85th Percentile)",
	);
	await mapping.waitUntilFieldsAndWriteBackAreShown();

	await takeElementScreenshot(
		mapping.levelBox("Portfolio"),
		"settings/connectionmapping_writeback.png",
	);
});

testWithDemo(
	"Take @screenshot of removing a type from the connection mapping",
	async ({ testData, overviewPage }) => {
		const [connection] = testData.connections;

		const settingsPage = await overviewPage.lightHousePage.goToSettings();
		const mapping = await settingsPage.goToConnectionMapping();
		await mapping.openConnection(connection.name);

		const removeDialog = await mapping.removeType("Bug");
		await takeDialogScreenshot(
			removeDialog.dialog,
			"settings/connectionmapping_remove.png",
		);
		await removeDialog.cancel();
	},
);

testWithDemo(
	"Take @screenshot of copying a connection mapping",
	async ({ request, testData, overviewPage }) => {
		const [connection] = testData.connections;
		const second = await duplicateConnection(
			request,
			connection.id,
			SECOND_DEMO_CONNECTION,
		);
		await addMappedType(request, second.id, 1, "Task");
		await removeMappedType(request, second.id, 1, "Bug");

		const settingsPage = await overviewPage.lightHousePage.goToSettings();
		const mapping = await settingsPage.goToConnectionMapping();
		await mapping.openConnection(connection.name);

		const copyDialog = await mapping.openCopyMappingFrom();
		await takeDialogScreenshot(
			copyDialog.dialog,
			"settings/connectionmapping_copy.png",
		);
		await copyDialog.cancel();
	},
);

testWithDemo(
	"Take @screenshot of a Team's types as checkboxes",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const team = await overviewPage.goToTeam(testData.teams[0].name);
		const settings = await team.editTeam();
		await expect(settings.workItemTypesSection).toBeVisible();
		await expect(
			settings.workItemTypesSection.getByRole("checkbox").first(),
		).toBeVisible();

		await takeElementScreenshot(
			settings.workItemTypesSection,
			"features/team_types_checkboxes.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of a Portfolio's types as checkboxes",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const portfolio = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);
		const settings = await portfolio.editPortfolio();
		await expect(settings.workItemTypesSection).toBeVisible();
		await expect(
			settings.workItemTypesSection.getByRole("checkbox").first(),
		).toBeVisible();

		await takeElementScreenshot(
			settings.workItemTypesSection,
			"features/portfolio_types_checkboxes.png",
		);
	},
);

test("Take @screenshot of the system info settings page", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const logs = await settingsPage.goToSystemInfo();
	await takePageScreenshot(logs.page, "settings/systeminfo.png");

	const systemInfoTable = logs.page.getByRole("table", {
		name: "system information",
	});
	await takeElementScreenshot(systemInfoTable, "settings/systeminfo_auth.png");
});

testWithDemo(
	"Take @screenshot of the Task Manager",
	async ({ testData, overviewPage }) => {
		// The popover is a picture of what this instance has: without the seeded connection it documents
		// the empty state instead of the feature.
		expect(testData.teams).not.toHaveLength(0);

		const [portfolio] = testData.portfolios;
		const [team] = testData.teams;
		const lighthousePage = overviewPage.lightHousePage;

		// Cancel all only shows while something can be stopped, so the picture needs work in the list.
		await lighthousePage.showActivity([
			{
				updateType: "Team",
				id: team.id,
				name: team.name,
				status: "InProgress",
			},
			{
				updateType: "Features",
				id: portfolio.id,
				name: portfolio.name,
				status: "Queued",
				waitingBehind: {
					name: team.name,
					updateType: "Team",
					isSameEntity: false,
				},
			},
			{
				updateType: "Forecasts",
				id: portfolio.id,
				name: portfolio.name,
				status: "Queued",
				waitingBehind: {
					name: portfolio.name,
					updateType: "Features",
					isSameEntity: true,
				},
			},
		]);

		await lighthousePage.showRecentProblems([
			{
				recordedAt: "2026-10-19T06:30:00Z",
				level: "Warning",
				source: "TeamUpdater",
				message: `Could not reach the work tracking system for Team '${team.name}' — retrying at the next refresh`,
			},
		]);

		const taskManager = await lighthousePage.openTaskManager();
		await expect(lighthousePage.cancelAllButton).toBeVisible();

		await takeElementScreenshot(taskManager, "settings/taskmanager.png");
	},
);

test("Take @screenshot of the encryption settings page", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const encryption = await settingsPage.goToEncryption();

	await takePageScreenshot(encryption.page, "settings/encryption.png");
});

test("Take @screenshot of the database management settings page", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const databaseManagement = await settingsPage.goToDatabaseManagement();
	await takePageScreenshot(
		databaseManagement.page,
		"settings/databasemanagement.png",
	);
});

test("Take @screenshot of blackout periods and recurring rules", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	let systemSettings = await settingsPage.goToCalendar();

	const startDate = formatLocalDate(new Date());
	const endDate = formatLocalDate(new Date(Date.now() + 24 * 60 * 60 * 1000));

	const blackoutPeriodDialog = await systemSettings.addBlackoutPeriod();
	await blackoutPeriodDialog.addBlackoutPeriod(
		"GCZ Meisterfeier",
		startDate,
		endDate,
	);
	await takeDialogScreenshot(
		blackoutPeriodDialog.page.getByRole("dialog"),
		"settings/blackoutPeriodConfiguration.png",
	);
	systemSettings = await blackoutPeriodDialog.saveBlackoutPeriod();

	const recurringRuleDialog = await systemSettings.addRecurringRule();
	await recurringRuleDialog.configureRule({
		weekdays: ["Monday", "Friday"],
		intervalWeeks: 2,
		startDate,
		description: "Sprint planning & review",
	});
	await takeDialogScreenshot(
		recurringRuleDialog.page.getByRole("dialog"),
		"settings/recurringBlackoutRuleConfiguration.png",
	);
	systemSettings = await recurringRuleDialog.saveRule();

	await takeElementScreenshot(
		systemSettings.blackoutPeriodsSection,
		"settings/blackoutPeriodsSection.png",
	);
});

testWithDemo(
	"Take @screenshot of the team deletion dialog",
	async ({ testData, overviewPage }) => {
		const teamsPage = await overviewPage.lightHousePage.goToOverview();
		const deleteTeamDialog = await teamsPage.deleteTeam(testData.teams[0].name);
		await takeElementScreenshot(
			deleteTeamDialog.page.getByRole("dialog"),
			"features/teams_delete.png",
			0.5,
			1000,
		);
		await deleteTeamDialog.cancel();
	},
);

testWithDemo(
	"Take @screenshot of the team detail forecasts, backtest and reality check",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		teamDetailPage.goToForecasts();

		const inTwoWeeksDate = new Date(Date.now() + 14 * 24 * 60 * 60 * 1000);
		await teamDetailPage.forecast(10, inTwoWeeksDate);
		await takePageScreenshot(teamDetailPage.page, "features/teamdetail.png", 3);

		await teamDetailPage.forecastNewWorkItems(["Bug"]);
		await takeElementScreenshot(
			teamDetailPage.page.getByText(
				"New Work Items Creation ForecastHistorical DataHistorical data that should be",
			),
			"features/creationforecast.png",
		);

		await teamDetailPage.runBacktest();
		await expect(teamDetailPage.backtestResultsSection).toBeVisible();
		await takeElementScreenshot(
			teamDetailPage.backtestForecastingSection.locator("../../.."),
			"features/backtest.png",
		);

		await teamDetailPage.runRealityCheck();
		await expect(teamDetailPage.realityCheckHeadline).toBeVisible();
		await takeDialogScreenshot(
			teamDetailPage.realityCheckDialog,
			"features/realitycheck.png",
			0.5,
			1000,
		);
		await teamDetailPage.closeRealityCheckWithEscape();
	},
);

testWithDemo(
	"Take @screenshot of the portfolio deletion dialog",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const deletePortfolioDialog = await overviewPage.deletePortfolio(
			testData.portfolios[0],
		);
		await takeElementScreenshot(
			deletePortfolioDialog.page.getByRole("dialog"),
			"features/portfolios_delete.png",
			0.5,
			1000,
		);
		await deletePortfolioDialog.cancel();
	},
);

testWithDemo(
	"Take @screenshot of the portfolio detail page",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const portfolioDetailPage = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);
		await takePageScreenshot(
			portfolioDetailPage.page,
			"features/portfoliodetail.png",
			3,
			PROGRESS_BARS_SETTLED_MS,
		);
	},
);

testWithDemo(
	"Take @screenshot of a Portfolio's default Feature sizing switch",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const portfolioDetailPage = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);
		const settings = await portfolioDetailPage.editPortfolio();
		await settings.toggleDefaultFeatureSizeConfiguration();
		await expect(settings.inferSizeSwitch).toBeVisible();

		await takeElementScreenshot(
			settings.defaultFeatureSizeSection,
			"features/portfolio_default_sizing.png",
		);
	},
);

// The populated overview, illustrating docs/teams/teams.md and docs/portfolios/portfolios.md.
// "installation/landingpage.png" is the same page before any data exists. The Team gets three reports
// so its Reports cell shows what the docs describe: two chips, then "+1 more".
testWithDemo(
	"Take @screenshot of the populated overview page",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.length).toBeGreaterThan(0);
		const teamName = testData.teams[0].name;

		await overviewPage.lightHousePage.goToOverview();
		const team = await overviewPage.goToTeam(teamName);
		let reports = await team.goToReports();
		for (const thenDays of [90, 30, 60]) {
			const report = await reports.createReport({ thenDays });
			reports = await report.backToReports();
		}

		await overviewPage.lightHousePage.goToOverview();
		await expect(overviewPage.teamReportsCell(teamName)).toContainText(
			"+1 more",
		);

		await takePageScreenshot(overviewPage.page, "features/overview.png", 3);
	},
);

// The whole backlog in one place. Illustrates docs/features/features.md, which shipped
// without an image. The nav label is the instance's own word for its Features; the demo data
// leaves Terminology at its seeded default, so "Features" is what the link reads here.
testWithDemo(
	"Take @screenshot of the Features page",
	async ({ testData, overviewPage }) => {
		expect(testData.portfolios.length).toBeGreaterThan(0);

		await overviewPage.lightHousePage.goToOverview();
		const featuresPage =
			await overviewPage.lightHousePage.goToFeatures("Features");

		await expect(featuresPage.featureRows.first()).toBeVisible();
		await expect(featuresPage.helpText).toBeVisible();

		await takePageScreenshot(featuresPage.page, "features/featuresview.png", 3);
	},
);

testWithDemo(
	"Take @screenshot of delivery creation (manual and rule-based)",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const portfolioDetailPage = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);
		const deliveryPage = await portfolioDetailPage.goToDeliveries();
		const addDeliveryPage = await deliveryPage.addDelivery();
		await addDeliveryPage.setDeliveryName("Next Release");

		const futureDate = formatLocalDate(
			new Date(Date.now() + 24 * 60 * 60 * 1000),
		);

		await addDeliveryPage.setDeliveryDate(futureDate);
		await addDeliveryPage.selectFeatureByIndex(0);
		await addDeliveryPage.selectFeatureByIndex(1);

		await takeDialogScreenshot(
			addDeliveryPage.page.getByRole("dialog"),
			"features/delivery_add.png",
			0.5,
			1000,
		);

		await addDeliveryPage.switchToRuleBased();

		await addDeliveryPage.addRule();
		await addDeliveryPage.setRuleField(0, "Type");
		await addDeliveryPage.setRuleOperator(0, "Equals");
		await addDeliveryPage.setRuleValue(0, "Epic");

		await addDeliveryPage.addRule();
		await addDeliveryPage.setRuleField(1, "State");
		await addDeliveryPage.setRuleOperator(1, "Not Equals");
		await addDeliveryPage.setRuleValue(1, "Closed");

		await addDeliveryPage.validateRules();

		await takeDialogScreenshot(
			addDeliveryPage.page.getByRole("dialog"),
			"features/delivery_rule_based.png",
			0.5,
			1000,
		);

		await addDeliveryPage.switchToManual();

		const savedDeliveryPage = await addDeliveryPage.save();
		const delivery = savedDeliveryPage.getDeliveryByName("Next Release");
		await delivery.toggleDetails();

		await takePageScreenshot(
			savedDeliveryPage.page,
			"features/delivery_detail.png",
			5,
			1000,
		);
	},
);
testWithDemo(
	"Take @screenshot of retiring a Delivery and reading the record it leaves",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const portfolioDetailPage = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);
		const deliveryPage = await portfolioDetailPage.goToDeliveries();

		const addDeliveryPage = await deliveryPage.addDelivery();
		await addDeliveryPage.setDeliveryName("Autumn Launch");
		await addDeliveryPage.setDeliveryDate(
			formatLocalDate(new Date(Date.now() + 24 * 60 * 60 * 1000)),
		);
		await addDeliveryPage.selectFeatureByIndex(0);
		await addDeliveryPage.selectFeatureByIndex(1);
		const savedDeliveryPage = await addDeliveryPage.save();

		const confirmation = await savedDeliveryPage
			.getDeliveryByName("Autumn Launch")
			.archive();

		await takeDialogScreenshot(
			savedDeliveryPage.page.getByRole("dialog"),
			"features/delivery_archive_confirm.png",
			0.5,
			1000,
		);

		await confirmation.archive();

		await savedDeliveryPage.openArchivedSection();
		const archived =
			savedDeliveryPage.getArchivedDeliveryByName("Autumn Launch");
		await archived.toggleDetails();

		await takePageScreenshot(
			savedDeliveryPage.page,
			"features/delivery_archived.png",
			5,
			1000,
		);
	},
);

testWithDemo(
	"Take @screenshot of the metrics date range selection",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();
		await metricsPage.waitUntilEveryChartHasLoaded();

		// The viewport shot catches all three ways of moving the window at once: the arrows on the
		// header, the label between them, and the open panel with its named ranges and pickers.
		const dateRange = new MetricsDateRange(metricsPage.page);
		await dateRange.open();

		await takePageScreenshot(
			metricsPage.page,
			"features/metrics/metricsdaterange.png",
		);

		await dateRange.close();
	},
);

testWithDemo(
	"Take @screenshot of the team metrics dashboard widgets",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();
		await metricsPage.waitUntilEveryChartHasLoaded();

		await takePageScreenshot(
			metricsPage.page,
			"features/metrics/metricsoverview.png",
		);

		const metricCategories = [
			MetricsCategories.FlowOverview,
			MetricsCategories.FlowMetrics,
			MetricsCategories.Predictability,
			MetricsCategories.PortfolioAndFeatures,
		];

		for (const category of metricCategories) {
			const metrics = await metricsPage.switchCategory(category);

			for (const metricWidget of metrics) {
				const coveredElsewhere =
					metricWidget.name === MetricsWidgetNames.EstimationVsCycleTime ||
					metricWidget.name === MetricsWidgetNames.FeatureSize ||
					metricWidget.name === MetricsWidgetNames.FeatureSizePercentiles ||
					metricWidget.name === MetricsWidgetNames.PercentilesOverTime ||
					metricWidget.name === MetricsWidgetNames.PbcOverTime;
				if (coveredElsewhere) {
					continue;
				}

				await takeElementScreenshot(
					metricWidget.Widget,
					`features/metrics/${metricWidget.Id}.png`,
				);
			}
		}
	},
);

testWithDemo(
	"Take @screenshot of a team's feature size",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const widgets = await metricsPage.switchCategory(
			MetricsCategories.PortfolioAndFeatures,
		);
		const featureSizeWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.FeatureSize,
			widgets,
		);
		await metricsPage.waitUntilEveryChartHasLoaded();

		await takeElementScreenshot(
			featureSizeWidget.Widget,
			"features/metrics/teamFeatureSize.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of named cycle times on the charts and the config editor",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(testData.teams[0].name);

		await teamDetail.editTeam();
		const cycleTimes = new CycleTimesEditor(page);
		await expect(cycleTimes.section).toBeVisible();
		await takeElementScreenshot(
			cycleTimes.section,
			"features/metrics/cycleTimesEditor.png",
		);

		await overviewPage.lightHousePage.goToOverview();
		const teamDetailAgain = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailAgain.goToMetrics();
		const flowMetrics = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);

		const scatterWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.CycleTimeScatterplot,
			flowMetrics,
		);
		await expect(scatterWidget.Widget).toBeVisible();
		const scatter = new CycleTimeScatterPlotChart(page, "cycleScatter");
		await expect.poll(() => scatter.countDots()).toBeGreaterThan(0);
		await scatter.selectDefinition("Analysis to Done");
		await expect
			.poll(() => scatter.getSelectedDefinition())
			.toContain("Analysis to Done");
		await takeElementScreenshot(
			scatterWidget.Widget,
			"features/metrics/cycleScatterNamedCycleTime.png",
		);

		const cumulativeWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.CumulativeStateTime,
			flowMetrics,
		);
		await expect(cumulativeWidget.Widget).toBeVisible();
		const cumulative = new CumulativeStateTimeChart(
			page,
			"stateTimeCumulative",
		);
		await cumulative.scopeToCycleTime("Lead Time (End to End)");
		await expect.poll(() => cumulative.countStateBars()).toBeGreaterThan(0);
		await takeElementScreenshot(
			cumulative.chart,
			"features/metrics/stateTimeCumulativeScoped.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of the blocked items rule editor",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(testData.teams[0].name);

		await teamDetail.editTeam();

		const blockedEditor = new BlockedRuleConfigEditor(page);
		await blockedEditor.enable();
		await expect(blockedEditor.builder).toBeVisible();
		await expect.poll(() => blockedEditor.ruleRows.count()).toBeGreaterThan(0);

		await takeElementScreenshot(
			blockedEditor.builder,
			"features/metrics/blockedRuleEditor.png",
		);
	},
);

// The CSV connection is the only connection the demo data seeds, so its level defaults blocks on
// Connection mapping list the Teams' Estimation and the Portfolios' Feature Owner Field and Estimation.
const DEMO_CONNECTION = "Demo Data CSV Connector";
const ESTIMATING_TEAM = "Team Zenith";

testWithDemo(
	"Take @screenshot of the connection defaults with the Teams' Estimation set",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(ESTIMATING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const settingsPage = await overviewPage.lightHousePage.goToSettings();
		const mapping = await settingsPage.goToConnectionMapping();
		await mapping.openConnection(DEMO_CONNECTION);
		await expect(mapping.levelDefaults("Team")).toBeVisible();
		await mapping.setTheTeamsEstimationDefault("Story Points", "Points");

		await takeElementScreenshot(
			mapping.levelDefaults("Team"),
			"settings/worktrackingsystems/connection-defaults.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of a Team following the level's Estimation default",
	async ({ request, testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(ESTIMATING_TEAM);
		await followTheConnectionsEstimation(request, ESTIMATING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const settingsPage = await overviewPage.lightHousePage.goToSettings();
		const mapping = await settingsPage.goToConnectionMapping();
		await mapping.openConnection(DEMO_CONNECTION);
		await mapping.setTheTeamsEstimationDefault("Story Points", "Points");
		const afterTheSave = await mapping.saveLevelDefaultAnswering(
			"Team",
			"Change the Estimation default?",
		);

		const team = await afterTheSave.goToTeam(ESTIMATING_TEAM);
		const settings = await team.editTeam();
		await settings.openEstimationSettings();
		await expect(settings.estimationFieldCombobox).toHaveText(
			"Level default (Story Points, Points)",
		);

		await takeElementScreenshot(
			settings.estimationSection,
			"features/team_estimation_connection_default.png",
		);
	},
);

// The list is shown on Jira and Azure DevOps connections only, and the demo data reads CSV, so this
// shot builds its own Jira connection with the two Additional Fields the docs' example names.
test("Take @screenshot of a Portfolio's Parent sources list", async ({
	request,
	overviewPage,
}) => {
	const connection = await createJiraConnection(request, "Jira Cloud", [
		{ id: 0, reference: "Caused by", displayName: "Is caused by" },
		{ id: 0, reference: "customfield_10200", displayName: "Program Ref" },
	]);
	const jiraStates = {
		toDo: ["To Do"],
		doing: ["In Progress"],
		done: ["Done"],
	};
	// Lighthouse lets you add a Portfolio only once a Team exists.
	await createTeam(
		request,
		"Lagunitas",
		connection.id,
		'project = "LGHTHSDMO" AND labels = "Lagunitas"',
		["Story", "Bug"],
		jiraStates,
	);
	const portfolio = await createPortfolio(
		request,
		"Oberon Initiative",
		connection.id,
		'project = "LGHTHSDMO" AND fixVersion = "Oberon Initiative"',
		["Epic"],
		jiraStates,
	);

	const overview = await overviewPage.lightHousePage.open();
	const portfolioDetail = await overview.goToPortfolio(portfolio.name);
	const settings = await portfolioDetail.editPortfolio();
	const parentSources = await settings.openParentSources();
	await parentSources.override();
	await parentSources.addSource("Is caused by");
	await parentSources.addSource("Program Ref");
	await parentSources.moveDown("Parent (default)");
	await parentSources.moveDown("Parent (default)");
	await parentSources.expectOrder([
		"Is caused by",
		"Program Ref",
		"Parent (default)",
	]);

	await takeElementScreenshot(
		parentSources.section,
		"features/parent_sources.png",
	);
});

// Scenario 11 ("It's Not Always What It Seems") seeds Team Gravity, whose whole characterisation is
// old work in progress — which makes it the one demo board where the At Risk widget has something to
// say. Scenario 0's team has four items in flight and none of them at risk, so it renders a zero:
// truthful, and a poor picture of what the widget is for.
const testWithOldItems = testWithDemoData(11);

testWithOldItems(
	"Take @screenshot of the SLE risk widget",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetail.goToMetrics();

		const overviewWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowOverview,
		);
		const atRisk = await metricsPage.getWidgetByName(
			MetricsWidgetNames.SleRisk,
			overviewWidgets,
		);
		await expect(atRisk.Widget).toBeVisible();

		// The count renders once the risks have arrived, and an em-dash until then — which is also
		// what a team with no target shows, so waiting on a digit is what tells the two apart.
		await expect(atRisk.Widget.getByTestId("sle-risk-count")).toHaveText(/\d/);

		await takeElementScreenshot(
			atRisk.Widget,
			"features/metrics/sleRiskWidget.png",
		);
	},
);

// Gravity is the one demo Team with refinement states, a Thursday Refinement and votes already cast,
// and GR-051 is the Work Item somebody wrote a comment on.
const REFINING_TEAM = "Team Gravity";
const COMMENTED_WORK_ITEM = "GR-051";

testWithOldItems(
	"Take @screenshot of the Refinement tab and a Work Item's votes and comments",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(REFINING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(REFINING_TEAM);
		const refinement = await teamDetail.goToRefinement();

		await expect(refinement.verdict).toBeVisible();
		await expect(refinement.voteColumnHeader).toBeVisible();
		await expect(refinement.enoughForLine).toBeVisible();
		await expect(refinement.workItemRow(COMMENTED_WORK_ITEM)).toBeVisible();
		await takePageScreenshot(teamDetail.page, "features/refinement.png", 3);

		const dialog = await refinement.openVotesAndComments(COMMENTED_WORK_ITEM);
		await expect(dialog).toContainText("Ana Lima");
		await takeDialogScreenshot(
			dialog,
			"features/refinement_comments.png",
			0.5,
			1000,
		);
	},
);

testWithOldItems(
	"Take @screenshot of the Refinement settings",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(REFINING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(REFINING_TEAM);
		const teamEdit = await teamDetail.editTeam();

		await expect(teamEdit.refinementSection).toContainText("Analysing");
		await takeElementScreenshot(
			teamEdit.refinementSection,
			"features/refinement_settings.png",
		);
	},
);

// Lightspeed's history is long enough for a Then that ended weeks ago, so Then and Now cover different
// days and the report shows real changes rather than "No change" on every line.
const REPORTING_TEAM = "Team Lightspeed";
const DAY_IN_MILLISECONDS = 24 * 60 * 60 * 1000;

testWithOldItems(
	"Take @screenshot of the Reports tab and a Then & Now report",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(REPORTING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(REPORTING_TEAM);
		const reports = await teamDetail.goToReports();
		const report = await reports.createReport({
			thenEndsOn: new Date(Date.now() - 45 * DAY_IN_MILLISECONDS),
			thenDays: 30,
		});

		await expect(report.panel("Cycle Time")).toBeVisible();
		await takePageScreenshot(
			teamDetail.page,
			"features/report_thenandnow.png",
			3,
		);

		const name = await report.readName();
		const list = await report.backToReports();
		await expect(list.reportLink(name)).toBeVisible();
		await takePageScreenshot(teamDetail.page, "features/reports.png", 3);
	},
);

testWithOldItems(
	"Take @screenshot of a report's notes",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(REPORTING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(REPORTING_TEAM);
		const reports = await teamDetail.goToReports();
		const report = await reports.createReport({
			thenEndsOn: new Date(Date.now() - 45 * DAY_IN_MILLISECONDS),
			thenDays: 30,
		});
		await report.addNote(
			"Two people joined the Team on 3 November, so it grew from five to seven.",
		);

		await takeElementScreenshot(report.notes, "features/report_notes.png");
	},
);

testWithOldItems(
	"Take @screenshot of the Create Report wizard",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(REPORTING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(REPORTING_TEAM);
		const reports = await teamDetail.goToReports();
		await reports.openCreateReport();
		const wizard = await reports.goToThenStep();

		await takeDialogScreenshot(wizard, "features/report_wizard.png");

		await reports.goToSectionsStep();
		await takeDialogScreenshot(wizard, "features/report_sections.png");
	},
);

testWithOldItems(
	"Take @screenshot of a Metrics report",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(REPORTING_TEAM);

		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(REPORTING_TEAM);
		const reports = await teamDetail.goToReports();
		const wizard = await reports.openMetricsReportFrom("Daily");
		await reports.openSettingsOf("Work Item Aging");
		await takeDialogScreenshot(
			wizard,
			"features/report_metrics_sections.png",
			3,
		);

		await reports.startFromInstead("Are we predictable?");
		const report = await reports.createWithTheseSections();
		await expect(report.drawingOf("Cycle Time Scatterplot")).toBeVisible();
		await takePageScreenshot(teamDetail.page, "features/report_metrics.png", 3);
	},
);

// The dependencies scenario seeds five Teams and a Portfolio, all with history enough for the wizard's default
// window. Creating for several owners is Premium, which CI covers by uploading a licence before Playwright runs.
const testWithManyOwners = testWithDemoData(12);
const ZENITH: ReportOwnerName = { name: "Team Zenith", kind: "Team" };
const GRAVITY: ReportOwnerName = { name: "Team Gravity", kind: "Team" };
const LIGHTSPEED: ReportOwnerName = { name: "Team Lightspeed", kind: "Team" };
const OCEAN_EXPLORER: ReportOwnerName = {
	name: "Project Ocean Explorer",
	kind: "Portfolio",
};
const QUARTER_REPORT = "Quarter against the last";
const RELEASE_REPORT = "Release check";

testWithManyOwners(
	"Take @screenshot of the Reports page with reports picked",
	async ({ testData, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(ZENITH.name);

		await overviewPage.lightHousePage.goToOverview();
		const reports = await overviewPage.lightHousePage.goToReports();
		await reports.createForEach(
			[ZENITH, GRAVITY, LIGHTSPEED, OCEAN_EXPLORER],
			QUARTER_REPORT,
		);
		await reports.createForEach([ZENITH, OCEAN_EXPLORER], RELEASE_REPORT);

		await reports.select(QUARTER_REPORT, GRAVITY);
		await reports.select(QUARTER_REPORT, LIGHTSPEED);
		await reports.select(RELEASE_REPORT, OCEAN_EXPLORER);
		await reports.waitForSelected(3);

		await takePageScreenshot(overviewPage.page, "features/reports_page.png", 3);
	},
);

testWithManyOwners(
	"Take @screenshot of the bulk report wizard choosing owners",
	async ({ testData, request, overviewPage }) => {
		expect(testData.teams.map((team) => team.name)).toContain(ZENITH.name);
		// Meridian keeps 100 days of history, less than the 180 days the default window reaches back.
		await keepHistoryFor(request, "Team Meridian", 100);

		await overviewPage.lightHousePage.goToOverview();
		const reports = await overviewPage.lightHousePage.goToReports();
		await reports.openBulkWizardAtOwners(QUARTER_REPORT);
		await reports.pickOwners([ZENITH, GRAVITY, OCEAN_EXPLORER]);
		await expect(reports.keptHistoryNote).toBeVisible();

		await takeDialogScreenshot(
			reports.dialog,
			"features/report_bulk_owners.png",
		);
	},
);

testWithManyOwners(
	"Take @screenshot of the bulk report result with an owner not created",
	async ({ testData, request, overviewPage }) => {
		const lightspeed = testData.teams.find(
			(team) => team.name === LIGHTSPEED.name,
		);
		expect(lightspeed).toBeDefined();

		await overviewPage.lightHousePage.goToOverview();
		const reports = await overviewPage.lightHousePage.goToReports();
		await reports.openBulkWizardAtOwners(QUARTER_REPORT);
		await reports.pickOwners([ZENITH, GRAVITY, LIGHTSPEED]);
		// Deleted after it was picked, so the run comes back with one owner it could not create a report for.
		await deleteTeam(request, lightspeed?.id ?? 0);
		await reports.createPicked(3, 2, 1);
		await expect(
			reports.resultLine(`Not created: ${LIGHTSPEED.name} no longer exists.`),
		).toBeVisible();

		await takeDialogScreenshot(
			reports.dialog,
			"features/report_bulk_result.png",
		);
	},
);

// Scenario 1 ("Too Much WIP" = Team Voyager) carries several blocked items, so the demo
// blocked-history backfill produces a Blocked Items Over Time chart with a real trend to
// screenshot and drill into.
const testWithBlockedHistory = testWithDemoData(1);

testWithBlockedHistory(
	"Take @screenshot of the blocked items over time chart",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetail.goToMetrics();

		const flowMetrics = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);
		const overTime = await metricsPage.getWidgetByName(
			MetricsWidgetNames.BlockedItemsOverTime,
			flowMetrics,
		);
		await expect(overTime.Widget).toBeVisible();
		await expect
			.poll(() => overTime.countBlockedOverTimeBars())
			.toBeGreaterThan(0);

		await takeElementScreenshot(
			overTime.Widget,
			"features/metrics/blockedCountHistory.png",
		);
	},
);

testWithBlockedHistory(
	"Take @screenshot of the blocked over time drill-through dialog",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetail = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetail.goToMetrics();

		const flowMetrics = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);
		const overTime = await metricsPage.getWidgetByName(
			MetricsWidgetNames.BlockedItemsOverTime,
			flowMetrics,
		);
		await expect(overTime.Widget).toBeVisible();
		await expect
			.poll(() => overTime.countBlockedOverTimeBars())
			.toBeGreaterThan(0);

		await overTime.openBlockedOverTimeDialogByLatestBar();
		await expect
			.poll(() => overTime.countBlockedItemsDialogRows())
			.toBeGreaterThan(0);

		await takeDialogScreenshot(
			overTime.blockedItemsDialog,
			"features/metrics/blockedOverTimeDrilldown.png",
		);
	},
);

testWithDemo(
	"@screenshot a flow coach reads the Work Item Age Percentiles card and switches the aging chart between cycle time and work item age percentiles",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const overviewWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowOverview,
		);
		const agePercentilesWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.WorkItemAgePercentiles,
			overviewWidgets,
		);
		await expect(agePercentilesWidget.Widget).toBeVisible();

		const agePercentilesCard = new WorkItemAgePercentilesCard(page);
		await expect(agePercentilesCard.title).toBeVisible();
		await expect
			.poll(() => agePercentilesCard.countPercentileValues())
			.toBeGreaterThan(0);

		await takeElementScreenshot(
			agePercentilesWidget.Widget,
			"features/metrics/workItemAgePercentilesCard.png",
		);

		const flowMetricsWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);
		const agingWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.WorkItemAgingChart,
			flowMetricsWidgets,
		);
		await expect(agingWidget.Widget).toBeVisible();

		const agingSelector = new WorkItemAgingReferenceLineSelector(page, "aging");
		await expect
			.poll(() => agingSelector.countReferenceLines())
			.toBeGreaterThan(0);
		expect(await agingSelector.isCycleTimeSelected()).toBe(true);

		// Both sources label their lines `<n>%`, so the active source is read
		// from the toggle. The previous assertions matched a "Work Item Age <n>%" label that no
		// longer exists and a cycle-time count that can no longer go to zero.
		await agingSelector.selectWorkItemAge();
		await expect.poll(() => agingSelector.isWorkItemAgeSelected()).toBe(true);
		await expect
			.poll(() => agingSelector.countReferenceLines())
			.toBeGreaterThan(0);

		await takeElementScreenshot(
			agingWidget.Widget,
			"features/metrics/agingWorkItemAgeReferenceLines.png",
		);

		await agingSelector.selectCycleTime();
		await expect.poll(() => agingSelector.isCycleTimeSelected()).toBe(true);
		await expect
			.poll(() => agingSelector.countReferenceLines())
			.toBeGreaterThan(0);
	},
);

// The two over-time Predictability widgets share one theme — "how has this
// metric been trending, day by day". Demo owners carry a backdated two-week
// history and past days are filled in, so both render a populated chart rather
// than the empty sentence.
testWithDemo(
	"@screenshot a flow coach reads the Percentiles Over Time trend for cycle time and work item age, then the dated Throughput process behaviour limits",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const predictabilityWidgets = await metricsPage.switchCategory(
			MetricsCategories.Predictability,
		);

		const percentilesOverTimeWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.PercentilesOverTime,
			predictabilityWidgets,
		);
		await expect(percentilesOverTimeWidget.Widget).toBeVisible();

		const percentilesOverTime = new PercentilesOverTimeWidget(page);
		await expect
			.poll(() => percentilesOverTime.isHorizonSelected(30))
			.toBe(true);
		await expect
			.poll(() => percentilesOverTime.countChartLines())
			.toBe(PERCENTILE_LINES.length);

		await takeElementScreenshot(
			percentilesOverTimeWidget.Widget,
			"features/metrics/percentilesOverTime.png",
		);

		// The Age tab drops the horizon — work item age is measured as of today —
		// so it needs its own image rather than reusing the cycle-time one.
		await percentilesOverTime.selectAge();
		await expect.poll(() => percentilesOverTime.isAgeSelected()).toBe(true);
		await expect
			.poll(() => percentilesOverTime.countChartLines())
			.toBe(PERCENTILE_LINES.length);

		await takeElementScreenshot(
			percentilesOverTimeWidget.Widget,
			"features/metrics/percentilesOverTimeWorkItemAge.png",
		);

		const pbcOverTimeWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.PbcOverTime,
			predictabilityWidgets,
		);
		await pbcOverTimeWidget.Widget.scrollIntoViewIfNeeded();
		await expect(pbcOverTimeWidget.Widget).toBeVisible();

		const pbcOverTime = new PbcOverTimeWidget(page);
		await expect
			.poll(() => pbcOverTime.isMetricSelected("Throughput"))
			.toBe(true);
		await expect
			.poll(() => pbcOverTime.countChartLines())
			.toBe(PBC_LIMIT_LINES.length);

		await takeElementScreenshot(
			pbcOverTimeWidget.Widget,
			"features/metrics/pbcOverTime.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of the cycle time work items dialog",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const availableWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowOverview,
		);
		const cycleTimePercentilesWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.CycleTimePercentiles,
			availableWidgets,
		);

		const workItemsDialog = await cycleTimePercentilesWidget.openDialog();
		await takeElementScreenshot(
			workItemsDialog.page.getByRole("dialog"),
			"features/metrics/workitemsdialog.png",
		);
		await workItemsDialog.close();
	},
);

testWithDemo(
	"Take @screenshot of the named cycle time selection on the Flow Overview percentiles widget",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const availableWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowOverview,
		);
		const widget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.CycleTimePercentiles,
			availableWidgets,
		);
		await expect(widget.Widget).toBeVisible();

		// "Analysis to Done" is the definition whose window genuinely differs from
		// the default on demo data, so the screenshot shows recomputed numbers
		// rather than the default ones under a named heading.
		const percentiles = new CycleTimePercentilesWidget(page, widget.Id);
		await expect
			.poll(
				async () => Object.keys(await percentiles.getPercentileValues()).length,
			)
			.toBeGreaterThan(0);
		await percentiles.selectScope("Analysis to Done");
		await expect
			.poll(() => percentiles.getSelectedScope())
			.toContain("Analysis to Done");

		await takeElementScreenshot(
			widget.Widget,
			"features/metrics/percentilesNamedCycleTime.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of the portfolio metrics widgets",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const portfolioDetailPage = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);

		await portfolioDetailPage.refreshFeatures();
		await expect(portfolioDetailPage.refreshFeatureButton).toBeEnabled({
			timeout: 90_000,
		});

		const portfolioMetricsPage = await portfolioDetailPage.goToMetrics();

		await expect(
			portfolioMetricsPage.page
				.locator('[data-testid="dashboard-item-predictabilityScore"]')
				.getByText(/%/),
		).toBeVisible({ timeout: 90_000 });
		await portfolioMetricsPage.waitUntilEveryChartHasLoaded();

		await takePageScreenshot(
			portfolioMetricsPage.page,
			"features/metrics/portfoliometricsoverview.png",
		);

		let availableWidgets = await portfolioMetricsPage.switchCategory(
			MetricsCategories.PortfolioAndFeatures,
		);
		const featureSizeWidget = await portfolioMetricsPage.getWidgetByName(
			MetricsWidgetNames.FeatureSize,
			availableWidgets,
		);
		await takeElementScreenshot(
			featureSizeWidget.Widget,
			"features/metrics/featuresize.png",
		);

		availableWidgets = await portfolioMetricsPage.switchCategory(
			MetricsCategories.Predictability,
		);
		const featureSizeProcessBehaviourWidget =
			await portfolioMetricsPage.getWidgetByName(
				MetricsWidgetNames.FeatureSizeProcessBehaviourChart,
				availableWidgets,
			);
		await takeElementScreenshot(
			featureSizeProcessBehaviourWidget.Widget,
			"features/metrics/featureSizeProcessBehaviourChart.png",
		);

		availableWidgets = await portfolioMetricsPage.switchCategory(
			MetricsCategories.FlowOverview,
		);
		const featureSizePercentilesWidget =
			await portfolioMetricsPage.getWidgetByName(
				MetricsWidgetNames.FeatureSizePercentiles,
				availableWidgets,
			);
		await takeElementScreenshot(
			featureSizePercentilesWidget.Widget,
			"features/metrics/featureSizePercentiles.png",
		);
	},
);
const workTrackingSystemConfiguration = [
	{
		workTrackingSystemName: "AzureDevOps",
		workTrackingSystemOptions: [
			{
				field: "Organization URL",
				value: "https://dev.azure.com/letpeoplework",
			},
		],
	},
	{
		workTrackingSystemName: "Jira",
		workTrackingSystemOptions: [
			{ field: "Jira URL", value: "https://letpeoplework.atlassian.net" },
			{ field: "Username (Email)", value: "benj@letpeople.work" },
		],
	},
	{
		workTrackingSystemName: "Linear",
		workTrackingSystemOptions: [
			{ field: "API Key", value: "lin_api_demoplaceholderkey0000000000" },
		],
	},
	{
		workTrackingSystemName: "ServiceNow",
		workTrackingSystemOptions: [
			{
				field: "ServiceNow Instance URL",
				value: "https://dev12345.service-now.com",
			},
			{ field: "Username", value: "lighthouse_integration" },
		],
	},
	{
		workTrackingSystemName: "CSV",
		workTrackingSystemOptions: [
			{ field: "Delimiter", value: "," },
			{ field: "Date Time Format", value: "yyyy-MM-dd HH:mm:ss" },
			{ field: "Tag Separator", value: "|" },
			{ field: "ID Column", value: "Key" },
			{ field: "Name Column", value: "Summary" },
			{ field: "State Column", value: "State" },
			{ field: "Type Column", value: "Type" },
			{ field: "Started Date Column", value: "Started Date" },
			{ field: "Closed Date Column", value: "Closed Date" },
		],
	},
];

for (const {
	workTrackingSystemName,
	workTrackingSystemOptions,
} of workTrackingSystemConfiguration) {
	testWithDemo(
		`Take @screenshot of ${workTrackingSystemName} Work Tracking System Connection creation`,
		async ({ overviewPage }) => {
			const systemConnections =
				await overviewPage.lighthousePage.goToConnections();
			const workTrackingSystemEditPage =
				await systemConnections.addConnection();

			await takePageScreenshot(
				workTrackingSystemEditPage.page,
				`concepts/worktrackingsystem_type_selection.png`,
				5,
				1000,
			);

			await workTrackingSystemEditPage.selectWorkTrackingSystemType(
				workTrackingSystemName,
			);

			for (const option of workTrackingSystemOptions) {
				await workTrackingSystemEditPage.setWorkTrackingSystemOption(
					option.field,
					option.value,
				);
			}

			await takePageScreenshot(
				workTrackingSystemEditPage.page,
				`concepts/worktrackingsystem_${workTrackingSystemName}.png`,
				5,
				1000,
			);
		},
	);
}

testWithDemo(
	"Take @screenshot of Work Item Aging chart with pace percentile bands",
	async ({ testData, page, overviewPage }) => {
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const flowMetricsWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);
		const agingWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.WorkItemAgingChart,
			flowMetricsWidgets,
		);
		await expect(agingWidget.Widget).toBeVisible();

		const agingChart = new WorkItemAgingChart(page, "aging");
		await agingChart.showPacePercentiles();
		await expect.poll(() => agingChart.countPaceBands()).toBeGreaterThan(0);

		await takeElementScreenshot(
			agingWidget.Widget,
			"features/metrics/aging_pace_percentiles.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of the work item dialog with the SLE risk column",
	async ({ testData, page, overviewPage }) => {
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const flowMetricsWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);
		const agingWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.WorkItemAgingChart,
			flowMetricsWidgets,
		);
		await expect(agingWidget.Widget).toBeVisible();

		await agingWidget.openDialog();

		const agingChart = new WorkItemAgingChart(page, "aging");
		await expect.poll(() => agingChart.countSleRiskCells()).toBeGreaterThan(0);

		// Worst first, which is how a coach reads it and what the column exists for.
		await agingChart.sortBySleRisk();
		await agingChart.sortBySleRisk();

		await takeElementScreenshot(
			page.getByRole("dialog"),
			"features/metrics/sle_risk_column.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of Wait States configuration and Flow Efficiency",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();

		const teamDetail = await overviewPage.goToTeam(testData.teams[0].name);
		const teamEdit = await teamDetail.editTeam();

		const waitStates = new WaitStatesEditor(page);
		await waitStates.enable();
		await waitStates.addWaitState("Waiting for Verification");
		await takeElementScreenshot(
			waitStates.section,
			"features/metrics/waitStatesEditor.png",
		);

		const teamDetailAfterSave = await teamEdit.save();
		const metricsPage = await teamDetailAfterSave.goToMetrics();

		const overviewWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowOverview,
		);
		const tileWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.FlowEfficiencyOverview,
			overviewWidgets,
		);
		await expect(tileWidget.Widget).toBeVisible();

		const tile = new FlowEfficiencyOverviewTile(page);
		await expect(tile.efficiencyValue).toContainText("%");
		await takeElementScreenshot(
			tileWidget.Widget,
			"features/metrics/flowEfficiencyConfigured.png",
		);

		const flowMetricsWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);
		const chartWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.CumulativeStateTime,
			flowMetricsWidgets,
		);
		await expect(chartWidget.Widget).toBeVisible();

		const chartEfficiency = new CumulativeChartFlowEfficiency(
			page,
			"stateTimeCumulative",
		);
		await expect(chartEfficiency.efficiencyNumber).toContainText("%");
		await expect(chartEfficiency.waitColourKey).toContainText("Wait");
		await takeElementScreenshot(
			chartWidget.Widget,
			"features/metrics/stateTimeCumulativeWaitStates.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of delivery over-time metrics charts",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();

		const portfolioDetailPage = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);
		const deliveryPage = await portfolioDetailPage.goToDeliveries();
		const delivery = deliveryPage.getDeliveryByName("Apollo Release");
		await delivery.toggleDetails();

		const metricsTab = new DeliveryMetricsTab(delivery);
		await metricsTab.openMetricsTab();

		await expect(metricsTab.burnupChart).toBeVisible();
		await expect
			.poll(() => metricsTab.countDrawnSeriesLines())
			.toBeGreaterThanOrEqual(1);
		await takeElementScreenshot(
			metricsTab.burnupChart,
			"features/deliveryBurnup.png",
		);

		await expect(metricsTab.predictabilityChart).toBeVisible();
		await metricsTab.showLikelihoodView();
		await expect(
			metricsTab.predictabilitySeriesLine("likelihood"),
		).toBeVisible();
		await takeElementScreenshot(
			metricsTab.predictabilityChart,
			"features/deliveryPredictabilityLikelihood.png",
		);

		await metricsTab.showWhenView();
		await expect(metricsTab.predictabilitySeriesLine("target")).toBeVisible();
		await takeElementScreenshot(
			metricsTab.predictabilityChart,
			"features/deliveryPredictabilityWhen.png",
		);

		await expect(metricsTab.feverChart).toBeVisible();
		await expect.poll(() => metricsTab.countFeverBubbles()).toBeGreaterThan(0);
		await takeElementScreenshot(
			metricsTab.feverChart,
			"features/deliveryFever.png",
		);

		await expect(metricsTab.epicSizeChart).toBeVisible();
		await expect.poll(() => metricsTab.countEpicSizeBars()).toBeGreaterThan(0);
		await takeElementScreenshot(
			metricsTab.epicSizeChart,
			"features/deliveryEpicSize.png",
		);
	},
);

// The Delivery as a plan. This is also the only automated look at the
// timeline that a browser takes: the chart's colours come from a stylesheet the unit tests mock
// away, and its axis needs a measured width it never gets there, so three defects in this feature
// passed their unit tests and were caught by eye. This shot is what would catch the fourth.
testWithDemo(
	"Take @screenshot of the delivery timeline",
	async ({ testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();

		const portfolioDetailPage = await overviewPage.goToPortfolio(
			testData.portfolios[0].name,
		);
		const deliveryPage = await portfolioDetailPage.goToDeliveries();
		const delivery = deliveryPage.getDeliveryByName("Apollo Release");
		await delivery.toggleDetails();

		const timelineTab = new DeliveryTimelineTab(delivery);
		await timelineTab.openTimelineTab();

		// The timeline is premium. If the instance has no licence the tab renders the notice
		// instead, and the shot would quietly become a picture of that — so it is ruled out here
		// rather than discovered in the docs.
		await expect(timelineTab.premiumNotice).toBeHidden();

		await expect(timelineTab.chart).toBeVisible();
		await expect.poll(() => timelineTab.countBars()).toBeGreaterThan(0);

		await takeElementScreenshot(
			timelineTab.tab,
			"features/deliveryTimeline.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of Cumulative Time per State chart scoped to a filtered work item",
	async ({ testData, page, overviewPage }) => {
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		const flowMetricsWidgets = await metricsPage.switchCategory(
			MetricsCategories.FlowMetrics,
		);
		const cumulativeWidget = await metricsPage.getWidgetByName(
			MetricsWidgetNames.CumulativeStateTime,
			flowMetricsWidgets,
		);
		await expect(cumulativeWidget.Widget).toBeVisible();

		const cumulativeChart = new CumulativeStateTimeChart(
			page,
			"stateTimeCumulative",
		);
		await expect
			.poll(() => cumulativeChart.countStateBars())
			.toBeGreaterThan(0);

		await cumulativeChart.searchPicker("TZ-");
		await cumulativeChart.selectFirstPickerOption();
		await expect.poll(() => cumulativeChart.countSelectedPickerChips()).toBe(1);

		await takeElementScreenshot(
			cumulativeWidget.Widget,
			"features/metrics/stateTimeCumulative_filtered.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of the Within SLE widget on the Flow Overview",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		await metricsPage.switchCategory(MetricsCategories.FlowOverview);

		const withinSle = new WithinSleWidget(page);
		await withinSle.waitUntilLoaded();
		await expect(withinSle.share).toBeVisible();
		await expect(withinSle.sentence).toBeVisible();
		await expect(withinSle.target).toBeVisible();

		await takeElementScreenshot(
			withinSle.widget,
			"features/metrics/withinSle.png",
		);
	},
);

testWithDemo(
	"Take @screenshot of the Within SLE Over Time chart in Predictability",
	async ({ page, testData, overviewPage }) => {
		await overviewPage.lightHousePage.goToOverview();
		const teamDetailPage = await overviewPage.goToTeam(testData.teams[0].name);
		const metricsPage = await teamDetailPage.goToMetrics();

		await metricsPage.switchCategory(MetricsCategories.Predictability);

		const withinSleOverTime = new WithinSleOverTimeWidget(page);
		// The first visit starts filling in the past days in the background, and they appear the next
		// time the chart is opened, so open it again until the line spans more than one day.
		await expect(async () => {
			await metricsPage.switchCategory(MetricsCategories.FlowOverview);
			await metricsPage.switchCategory(MetricsCategories.Predictability);
			expect(await withinSleOverTime.countPlottedDays()).toBeGreaterThan(1);
		}).toPass({ timeout: 60_000 });
		await withinSleOverTime.waitUntilLoaded();
		await withinSleOverTime.widget.scrollIntoViewIfNeeded();
		await expect(withinSleOverTime.title).toBeVisible();
		await expect.poll(() => withinSleOverTime.isHorizonSelected(30)).toBe(true);
		await expect
			.poll(() => withinSleOverTime.countChartLines())
			.toBeGreaterThan(0);

		await takeElementScreenshot(
			withinSleOverTime.widget,
			"features/metrics/withinSleOverTime.png",
		);
	},
);
