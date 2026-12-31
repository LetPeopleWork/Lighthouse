import type { Locator, Page } from "@playwright/test";
import { getLastUpdatedDateFromText } from "../../helpers/dates";
import { ItemListView } from "../common/ItemListView";
import { MetricsPage } from "../metrics/MetricsPage";
import { ReportsListPage } from "../reports/ReportsListPage";
import { DeliveriesPage } from "./Deliveries/DeliveriesPage";
import { PortfolioEditPage } from "./PortfolioEditPage";

export class PortfolioDetailPage {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	/** The Features list once it has read its Features; the overview page never renders one, so a stale page cannot satisfy it. */
	get featureListReady(): Locator {
		return this.page.locator('[data-widget-status="ready"]').filter({
			has: this.page.getByTestId("hide-completed-features-toggle"),
		});
	}

	async waitUntilFeatureListReady(): Promise<PortfolioDetailPage> {
		await this.featureListReady.waitFor();
		return this;
	}

	/** The unit's list of items, read the way a reader sees it. */
	get itemList(): ItemListView {
		return new ItemListView(this.page);
	}

	getFeatureLink(feature: string): Locator {
		const featureLink = this.page.getByRole("link", { name: feature });
		return featureLink;
	}

	/**
	 * Addressed by the name cell rather than by the row's text: a row now carries the names of the
	 * Features it waits on as well as its own, so matching anywhere in the row finds both ends of a
	 * dependency and Playwright refuses to choose between them.
	 */
	getFeatureRow(featureName: string): Locator {
		return this.page.getByRole("row").filter({
			has: this.page.locator('[data-field="name"]', { hasText: featureName }),
		});
	}

	/** The icons of the listed items that are being worked on right now. */
	get activeWorkIndicators(): Locator {
		return this.page.getByTestId("active-work-indicator");
	}

	/** The open tooltip that names the Teams at work on an item. */
	get activeWorkTooltip(): Locator {
		return this.page.getByRole("tooltip", {
			name: /is actively being worked on by:/,
		});
	}

	getFeatureInProgressIcon(feature: string): Locator {
		return this.getFeatureRow(feature).getByTestId("active-work-indicator");
	}

	getFeatureForecastCell(featureName: string): Locator {
		return this.getFeatureRow(featureName).getByTestId("feature-forecast-cell");
	}

	getFeatureHasWarning(featureName: string): Locator {
		return this.getFeatureRow(featureName).getByTestId("warnings");
	}

	getTeamLinkForFeature(teamName: string, index: number): Locator {
		const teamLink = this.page.getByRole("link", { name: teamName }).nth(index);
		return teamLink;
	}

	async getLastUpdatedDate(): Promise<Date> {
		const lastUpdatedText =
			(await this.page
				.getByRole("heading", { name: /^Last Updated/ })
				.textContent()) ?? "";
		return getLastUpdatedDateFromText(lastUpdatedText);
	}

	async editPortfolio(): Promise<PortfolioEditPage> {
		await this.goToSettings();

		return new PortfolioEditPage(this.page);
	}

	async goToSettings(): Promise<void> {
		await this.page.getByRole("tab", { name: "Settings" }).click();
	}

	/** The types section of the Settings form; it lists the Portfolio level's types on the connection once the form has loaded. */
	get settingsMappedTypes(): Locator {
		return this.page.getByText(/^From the .+ level on this connection$/);
	}

	/** The types the form has ticked. */
	get settingsTickedTypes(): Locator {
		return this.page.getByRole("checkbox", { checked: true });
	}

	async refreshFeatures(): Promise<void> {
		await this.refreshFeatureButton.click();
	}

	async goToMetrics(): Promise<MetricsPage> {
		await this.page.getByRole("tab", { name: "Metrics" }).click();
		return new MetricsPage(this.page, "portfolio");
	}

	/** The notes above the list, about items another unit holds and items without a parent. */
	get notes(): Locator {
		return this.page.getByRole("alert").filter({
			hasText:
				/(belongs? to another|(has|have) no parent on the next level up)/,
		});
	}

	async goToDeliveries(): Promise<DeliveriesPage> {
		await this.page.getByRole("tab", { name: "Deliveries" }).click();

		return new DeliveriesPage(this.page);
	}

	get refreshFeatureButton(): Locator {
		return this.page.getByRole("button", { name: "Refresh Features" });
	}

	get portfolioId(): number {
		const url = new URL(this.page.url());
		const portfolioId = url.pathname.split("/").pop() ?? "0";
		return Number.parseInt(portfolioId, 10);
	}

	get reportsTab(): Locator {
		return this.page.getByRole("tab", { name: "Reports", exact: true });
	}

	/** The Reports tab of an upper unit, on whatever level the unit sits. */
	async goToReports(): Promise<ReportsListPage> {
		await this.reportsTab.click();
		await this.page.waitForURL(/\/levels\/\d+\/units\/\d+\/reports$/);
		return new ReportsListPage(this.page).waitUntilReady();
	}
}
