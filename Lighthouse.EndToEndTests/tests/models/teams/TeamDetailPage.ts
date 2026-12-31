import type { Locator, Page } from "@playwright/test";
import { getLastUpdatedDateFromText } from "../../helpers/dates";
import { ItemListView } from "../common/ItemListView";
import { MetricsPage } from "../metrics/MetricsPage";
import { ReportsListPage } from "../reports/ReportsListPage";
import { TeamEditPage } from "./TeamEditPage";
import { TeamRefinementPage } from "./TeamRefinementPage";

export class TeamDetailPage {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	async updateTeamData(): Promise<void> {
		await this.updateTeamDataButton.click();
	}

	async editTeam(): Promise<TeamEditPage> {
		await this.goToSettings();

		return new TeamEditPage(this.page);
	}

	async goToSettings(): Promise<void> {
		await this.page.getByRole("tab", { name: "Settings" }).click();
	}

	/** The types section of the Settings form; it lists the Team level's types on the connection once the form has loaded. */
	get settingsMappedTypes(): Locator {
		return this.page.getByText(/^From the .+ level on this connection$/);
	}

	/** The types the form has ticked. */
	get settingsTickedTypes(): Locator {
		return this.page.getByRole("checkbox", { checked: true });
	}

	get featureListReady(): Locator {
		return this.page.locator('[data-widget-status="ready"]').filter({
			has: this.page.getByTestId("hide-completed-features-toggle"),
		});
	}

	/** The unit's list of items, read the way a reader sees it. */
	get itemList(): ItemListView {
		return new ItemListView(this.page);
	}

	async getNumberOfFeatures(): Promise<number> {
		await this.featureListReady.waitFor();
		const grid = this.page.getByRole("grid");

		// MUI puts data rows inside a rowgroup
		const rows = grid.getByRole("row").filter({
			hasNot: grid.getByRole("columnheader"),
		});

		return await rows.count();
	}

	async forecast(howMany: number, targetDate?: Date): Promise<number> {
		await this.page
			.getByRole("spinbutton", { name: "Number of Work Items" })
			.fill(`${howMany}`);

		if (targetDate) {
			const month = (targetDate.getMonth() + 1).toString();
			const day = targetDate.getDate().toString();
			const year = targetDate.getFullYear().toString();

			const targetDateGroup = this.page
				.getByRole("group", { name: "Target Date" })
				.first();

			await targetDateGroup
				.getByRole("spinbutton", { name: "Month" })
				.fill(month);

			await targetDateGroup.getByRole("spinbutton", { name: "Day" }).fill(day);

			await targetDateGroup
				.getByRole("spinbutton", { name: "Year" })
				.fill(year);
		}

		const likelihood =
			(await this.page.getByRole("heading", { name: "%" }).textContent()) ??
			"0";
		const parsedLikelihood = Number.parseFloat(
			likelihood.replace(/[^0-9.]/g, ""),
		);

		return parsedLikelihood;
	}

	async forecastNewWorkItems(workItemsTypes: string[]) {
		for (const itemType of workItemsTypes) {
			await this.page
				.getByRole("combobox", { name: "New Work Item Type" })
				.click();

			await this.page.keyboard.insertText(itemType);

			await this.page.keyboard.press("Enter");
		}
	}

	async runBacktest(): Promise<void> {
		await this.page.getByLabel("Historical Window (Days)").fill("30");
	}

	get backtestResultsSection(): Locator {
		return this.page.getByText("Backtest Results");
	}

	get backtestForecastingSection(): Locator {
		return this.page.getByRole("heading", { name: "Forecast Backtesting" });
	}

	private get backtestForecastingCard(): Locator {
		return this.backtestForecastingSection.locator(
			"xpath=ancestor::div[contains(@class, 'MuiCard-root')][1]",
		);
	}

	get runRealityCheckButton(): Locator {
		return this.backtestForecastingCard.getByRole("button", {
			name: "Run reality check",
			exact: true,
		});
	}

	async runRealityCheck(): Promise<void> {
		await this.runRealityCheckButton.click();
	}

	// The answer opens in a dialog. Found by its role and name, never by a level icon: production builds
	// strip the test ids MUI puts on icons.
	get realityCheckDialog(): Locator {
		return this.page.getByRole("dialog", { name: /reality check/i });
	}

	// The summary's headline, in each of the forms it takes: every scenario ran, some could not, none could.
	get realityCheckHeadline(): Locator {
		return this.realityCheckDialog.getByText(
			/^(Backtested \d+ (of \d+ )?scenarios? · \d+ forecasts?|None of the \d+ scenarios could be backtested)$/,
		);
	}

	// A level's bar is named by its text alternative, which starts with the level. Anchored, because a
	// name pattern otherwise matches anywhere in the name.
	realityCheckLevelBar(level: 50 | 70 | 85 | 95): Locator {
		return this.realityCheckDialog.getByRole("img", {
			name: new RegExp(`^${level}th `),
		});
	}

	get realityCheckExplanationIcon(): Locator {
		return this.backtestForecastingCard.getByRole("button", {
			name: "What does the reality check do?",
			exact: true,
		});
	}

	get realityCheckTable(): Locator {
		return this.realityCheckDialog.getByRole("table");
	}

	get realityCheckWindowRows(): Locator {
		return this.realityCheckTable.locator('th[scope="row"]');
	}

	async closeRealityCheckWithEscape(): Promise<void> {
		await this.page.keyboard.press("Escape");
	}

	async clickBacktestHistoricalThroughputTab(): Promise<void> {
		await this.page.getByRole("tab", { name: "Historical Throughput" }).click();
	}

	get backtestHistoricalThroughputChart(): Locator {
		return this.page.getByText("Historical Throughput").locator("../..");
	}

	async goToFeatures(): Promise<void> {
		await this.page.getByRole("tab", { name: "Features" }).click();
		await this.featureListReady.waitFor();
	}

	async goToMetrics(): Promise<MetricsPage> {
		await this.page.getByRole("tab", { name: "Metrics" }).click();
		return new MetricsPage(this.page, "team");
	}

	async goToForecasts(): Promise<void> {
		await this.page.getByRole("tab", { name: "Forecasts" }).click();
	}

	get refinementTab(): Locator {
		return this.page.getByRole("tab", { name: "Refinement", exact: true });
	}

	// A disabled tab takes no pointer events, so the tooltip is reached through the label inside it,
	// which the page keeps hoverable for exactly this reason.
	async refinementTabTooltip(): Promise<Locator> {
		await this.refinementTab.getByText("Refinement", { exact: true }).hover();
		// biome-ignore lint/plugin: Only the hovered tab's tooltip is open at this point, so the match is single.
		return this.page.getByRole("tooltip");
	}

	async goToRefinement(): Promise<TeamRefinementPage> {
		await this.refinementTab.click();
		await this.page.waitForURL(/\/levels\/1\/units\/\d+\/refinement$/);
		return new TeamRefinementPage(this.page);
	}

	get reportsTab(): Locator {
		return this.page.getByRole("tab", { name: "Reports", exact: true });
	}

	async goToReports(): Promise<ReportsListPage> {
		await this.reportsTab.click();
		await this.page.waitForURL(/\/levels\/1\/units\/\d+\/reports$/);
		return new ReportsListPage(this.page).waitUntilReady();
	}

	async getLastUpdatedDate(): Promise<Date> {
		const lastUpdatedText =
			(await this.page
				.getByRole("heading", { name: /^Last Updated/ })
				.textContent()) ?? "";
		return getLastUpdatedDateFromText(lastUpdatedText);
	}

	getFeatureLink(featureName: string): Locator {
		return this.page.getByRole("link", { name: featureName });
	}

	get updateTeamDataButton(): Locator {
		return this.page.getByRole("button", { name: "Update Team Data" });
	}

	get throughputQuickSettingButton(): Locator {
		return this.page.getByRole("button", { name: /^Throughput:/ });
	}

	async getThroughputQuickSettingTooltip(): Promise<string> {
		return (
			(await this.throughputQuickSettingButton.getAttribute("aria-label")) ?? ""
		);
	}

	get teamId(): number {
		const url = new URL(this.page.url());
		const teamId = url.pathname.split("/").pop() ?? "0";
		return Number.parseInt(teamId, 10);
	}
}
