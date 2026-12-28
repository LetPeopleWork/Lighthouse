import {
	expect,
	type Locator,
	type Page,
	type Request,
	type Response,
	type Route,
} from "@playwright/test";
import { formatLocalDate } from "../../helpers/dates";
import { WorkItemsDialog } from "./WorkItemsDialog";

export class MetricsWidget {
	page: Page;
	widgetId: string;
	name: string;
	constructor(page: Page, name: string, widgetId: string) {
		this.page = page;
		this.name = name;
		this.widgetId = widgetId;
	}

	async openDialog(): Promise<WorkItemsDialog> {
		await this.waitUntilLoaded();
		await this.ViewDataButton.click();
		const dialog = new WorkItemsDialog(this.page);
		await dialog.dialog.waitFor({ state: "visible" });
		return dialog;
	}

	get Id(): string {
		return this.widgetId;
	}

	get Name(): string {
		return this.name;
	}

	get ViewDataButton(): Locator {
		return this.page.getByTestId(`widget-view-data-${this.widgetId}`);
	}

	get InfoButton(): Locator {
		return this.page.getByTestId(`widget-info-${this.widgetId}`);
	}

	get Widget(): Locator {
		return this.page.locator(`[data-testid="dashboard-item-${this.widgetId}"]`);
	}

	/**
	 * The frame drawn round the chart. It is on screen before the chart's data, so seeing it says
	 * nothing about the data; its `data-widget-status` does.
	 */
	get Frame(): Locator {
		return this.Widget.getByTestId(`widget-shell-${this.widgetId}`);
	}

	/** Waits until the chart shows the selected window, and fails at once if it could not load. */
	async waitUntilLoaded(): Promise<void> {
		const frame = `[data-testid="widget-shell-${this.widgetId}"]`;
		await this.Widget.locator(
			`${frame}[data-widget-status="ready"], ${frame}[data-widget-status="error"]`,
		).waitFor({ timeout: 30_000 });
		await expect(
			this.Frame,
			`${this.name} could not be loaded`,
		).toHaveAttribute("data-widget-status", "ready");
	}

	async waitUntilLoading(): Promise<void> {
		await expect(this.Frame).toHaveAttribute("data-widget-status", "loading");
	}

	get forecastFilterToggle(): Locator {
		return this.Widget.getByLabel(/^Use filtered/i);
	}

	async toggleForecastFilter(): Promise<void> {
		await this.waitUntilLoaded();
		await this.forecastFilterToggle.click();
	}

	async isForecastFilterEnabled(): Promise<boolean> {
		await this.waitUntilLoaded();
		return await this.forecastFilterToggle.isChecked();
	}

	async snapshotChartContent(): Promise<string> {
		await this.waitUntilLoaded();
		return (await this.Widget.innerText()) ?? "";
	}

	get staleOverviewCount(): Locator {
		return this.Widget.getByTestId("stale-overview-count");
	}

	async getStaleOverviewCount(): Promise<number> {
		await this.waitUntilLoaded();
		const text = (await this.staleOverviewCount.innerText()) ?? "0";
		return Number(text.replace(/\D/g, ""));
	}

	get blockedOverviewCount(): Locator {
		return this.Widget.getByTestId("blocked-overview-count");
	}

	async getBlockedOverviewCount(): Promise<number> {
		await this.waitUntilLoaded();
		const text = (await this.blockedOverviewCount.innerText()) ?? "0";
		return Number(text.replace(/\D/g, ""));
	}

	get trendChrome(): Locator {
		return this.Widget.getByTestId(`widget-trend-${this.widgetId}`);
	}

	get trendArrow(): Locator {
		return this.Widget.getByTestId(`widget-trend-arrow-${this.widgetId}`);
	}

	/**
	 * The rendered trend direction, read off the arrow glyph the shell paints.
	 *
	 * "none" means the neutral no-baseline placeholder ("—") is showing: the
	 * widget found no comparison point and rendered nothing directional. That is
	 * the authoritative signal, carried by the shell's own data-nobaseline
	 * attribute.
	 *
	 * The direction itself is only distinguishable by the MUI arrow glyph, and
	 * MUI strips its icon data-testid from production builds, so the glyph is
	 * identified by its (stable, per-icon) SVG path. An unrecognised glyph
	 * returns "unknown" rather than silently reading as "none".
	 */
	async getTrendDirection(): Promise<
		"up" | "down" | "flat" | "none" | "unknown"
	> {
		await this.waitUntilLoaded();
		if ((await this.trendArrow.getAttribute("data-nobaseline")) === "true") {
			return "none";
		}

		const directionByGlyphPath = new Map<string, "up" | "down" | "flat">([
			["M9 5v2h6.59L4 18.59 5.41 20 17 8.41V15h2V5z", "up"], // NorthEast
			["M19 9h-2v6.59L5.41 4 4 5.41 15.59 17H9v2h10z", "down"], // SouthEast
			["m15 5-1.41 1.41L18.17 11H2v2h16.17l-4.59 4.59L15 19l7-7z", "flat"], // East
		]);

		const glyphPath = await this.trendArrow
			.locator("svg path")
			.first()
			.getAttribute("d");

		if (glyphPath === null) {
			return "unknown";
		}

		return directionByGlyphPath.get(glyphPath) ?? "unknown";
	}

	get ragStatusIndicator(): Locator {
		return this.Widget.getByTestId("rag-status");
	}

	async getRagStatus(): Promise<string> {
		await this.waitUntilLoaded();
		return (await this.ragStatusIndicator.getAttribute("data-rag")) ?? "";
	}

	get staleAgingBubbles(): Locator {
		return this.Widget.getByTestId("aging-bubble-stale");
	}

	async countStaleAgingBubbles(): Promise<number> {
		await this.waitUntilLoaded();
		return this.staleAgingBubbles.count();
	}

	async openDialogFromStaleBubble(): Promise<WorkItemsDialog> {
		await this.waitUntilLoaded();
		await this.staleAgingBubbles.first().click();
		return new WorkItemsDialog(this.page);
	}

	/**
	 * Any bubble on the aging chart. Deliberately not the stale-bubble locator above: only bubbles
	 * holding a stale item carry a test id, so a spec using that one silently depends on the demo
	 * data producing staleness — a second thing that can fail, unrelated to what is being asserted.
	 *
	 * Reached by its aria-label rather than by its role, which is the one place in this suite where
	 * that is the right way round. Each marker is an HTML button inside the chart's foreignObject,
	 * and the chart hides its whole SVG surface from the accessibility tree — so getByRole finds
	 * none of them however the name is written, while a CSS lookup finds all of them. Matching on
	 * the label's own prefix keeps it stable against markers being added or reordered; the widget's
	 * own "View Data" button carries a matching prefix and is excluded by the foreignObject, which
	 * only the chart's markers sit inside.
	 */
	get agingBubbles(): Locator {
		return this.Widget.locator('foreignObject button[aria-label^="View "]');
	}

	async openDialogFromBubble(): Promise<WorkItemsDialog> {
		await this.waitUntilLoaded();
		await this.agingBubbles.first().click();
		const dialog = new WorkItemsDialog(this.page);
		await dialog.dialog.waitFor({ state: "visible" });
		return dialog;
	}

	// The blocked-over-time chart is a MUI-X BarChart; each column snapshot is a
	// <rect class="MuiBarChart-element">. The rightmost bar is the most recent
	// (today) snapshot.
	get blockedOverTimeBars(): Locator {
		return this.Widget.locator("rect.MuiBarChart-element");
	}

	async countBlockedOverTimeBars(): Promise<number> {
		await this.waitUntilLoaded();
		return this.blockedOverTimeBars.count();
	}

	get blockedItemsDialog(): Locator {
		return this.page.getByRole("dialog");
	}

	get blockedItemsDialogRows(): Locator {
		return this.blockedItemsDialog.locator(".MuiDataGrid-row");
	}

	async countBlockedItemsDialogRows(): Promise<number> {
		return this.blockedItemsDialogRows.count();
	}

	/**
	 * Clicks the latest (rightmost) bar on the Blocked Items Over Time chart,
	 * which drills into the items blocked at that date and lists them in the
	 * shared WorkItemsDialog.
	 */
	async openBlockedOverTimeDialogByLatestBar(): Promise<WorkItemsDialog> {
		await this.waitUntilLoaded();
		await this.blockedOverTimeBars.last().click();
		await this.blockedItemsDialog.waitFor({ state: "visible" });
		return new WorkItemsDialog(this.page);
	}
}

/**
 * Drives the Cycle Time Percentiles widget on Flow Overview, including the
 * premium named-cycle-time scope selector. Under a named selection the widget
 * re-plots against that definition's window and the SLE-driven RAG chip is
 * suppressed (WidgetShell renders no chip for ragStatus "none"); the "no SLE
 * target" explanation lives in the header tip tooltip, not in the card body.
 */
export class CycleTimePercentilesWidget {
	private readonly widget: Locator;
	private readonly frame: MetricsWidget;

	constructor(
		public readonly page: Page,
		widgetId = "percentiles",
	) {
		this.frame = new MetricsWidget(page, widgetId, widgetId);
		this.widget = this.frame.Widget;
	}

	get Widget(): Locator {
		return this.widget;
	}

	get scopeSelector(): Locator {
		return this.widget.getByRole("combobox", { name: /cycle time scope/i });
	}

	get ragChip(): Locator {
		return this.widget.getByTestId("rag-status");
	}

	async getSelectedScope(): Promise<string> {
		await this.frame.waitUntilLoaded();
		return (await this.scopeSelector.textContent())?.trim() ?? "";
	}

	async listScopeOptions(): Promise<string[]> {
		await this.frame.waitUntilLoaded();
		await this.scopeSelector.click();
		const options = this.page.getByRole("option");
		await options.first().waitFor();
		const labels = await options.allTextContents();
		await this.page.keyboard.press("Escape");
		await this.page
			.getByRole("listbox")
			.waitFor({ state: "detached" })
			.catch(() => {});
		return labels.map((label) => label.trim());
	}

	/**
	 * Selects a scope and waits for the percentile refetch it triggers to land.
	 * The combobox label flips synchronously on click, so callers that only wait
	 * on the label can still read the previous scope's table.
	 */
	async selectScope(name: string): Promise<void> {
		// Returning to Default clears the scoped state from memory and issues NO
		// request, so only a named selection has a response to wait for. Waiting
		// unconditionally would just burn the timeout on every Default selection.
		const isNamedSelection = name !== "Default";
		const responsePromise = isNamedSelection
			? this.page.waitForResponse(
					(response) =>
						Boolean(
							variablesAskedWith(response.request(), "CycleTimePercentiles")
								?.definitionId,
						),
					{ timeout: 15000 },
				)
			: null;

		await this.frame.waitUntilLoaded();
		await this.scopeSelector.click();
		await this.page.getByRole("option", { name, exact: true }).click();
		await this.page
			.getByRole("listbox")
			.waitFor({ state: "detached" })
			.catch(() => {});

		await responsePromise;
		await this.frame.waitUntilLoaded();
	}

	/**
	 * Reads the rendered percentile table as "{percentile}th" -> days pairs, e.g.
	 * { "50th": 8, "85th": 14 }. Returns an empty record while the widget shows
	 * "No data available".
	 */
	async getPercentileValues(): Promise<Record<string, number>> {
		await this.frame.waitUntilLoaded();
		const rows = this.widget.locator("tbody tr");
		const rowCount = await rows.count();
		const values: Record<string, number> = {};

		for (let index = 0; index < rowCount; index++) {
			const cells = rows.nth(index).locator("td");
			const label = ((await cells.nth(0).textContent()) ?? "").trim();
			const valueText = ((await cells.nth(1).textContent()) ?? "").trim();
			const match = valueText.match(/(\d+)\s+days?/i);
			if (label && match) {
				values[label] = Number(match[1]);
			}
		}

		return values;
	}

	async hasRagChip(): Promise<boolean> {
		await this.frame.waitUntilLoaded();
		return (await this.ragChip.count()) > 0;
	}
}

export class WorkItemAgePercentilesCard {
	private readonly card: Locator;
	private readonly frame: MetricsWidget;

	constructor(public readonly page: Page) {
		this.frame = new MetricsWidget(
			page,
			MetricsWidgetNames.WorkItemAgePercentiles,
			"workItemAgePercentiles",
		);
		this.card = this.frame.Widget;
	}

	get widget(): Locator {
		return this.card;
	}

	get title(): Locator {
		return this.card.getByText("Work Item Age Percentiles", { exact: true });
	}

	get percentileValues(): Locator {
		return this.card.getByText(/\d+ days?$/);
	}

	async countPercentileValues(): Promise<number> {
		await this.frame.waitUntilLoaded();
		return this.percentileValues.count();
	}

	/**
	 * The placeholder the card paints instead of the table when every percentile
	 * came back as zero. This is the shape the card took for any past range before
	 * the age-as-of fix: the population was selected correctly, but every item that
	 * had since closed projected to age 0 and was dropped, leaving nothing to plot.
	 */
	get noWorkInProgressPlaceholder(): Locator {
		return this.card.getByText("No work in progress", { exact: true });
	}

	/**
	 * Reads the rendered table as "{percentile}th" -> days, e.g. { "85th": 6 }.
	 * Returns an empty record while the card shows its placeholder instead of a
	 * table, so callers can tell "no rows" apart from "rows reading zero".
	 */
	async getPercentileValues(): Promise<Record<string, number>> {
		await this.frame.waitUntilLoaded();
		const rows = this.card.locator("tbody tr");
		const rowCount = await rows.count();
		const values: Record<string, number> = {};

		for (let index = 0; index < rowCount; index++) {
			const cells = rows.nth(index).locator("td");
			const label = ((await cells.nth(0).textContent()) ?? "").trim();
			const valueText = ((await cells.nth(1).textContent()) ?? "").trim();
			const match = valueText.match(/(\d+)\s+days?/i);
			if (label && match) {
				values[label] = Number(match[1]);
			}
		}

		return values;
	}
}

/**
 * What a request asked a GraphQL question about, or null when it asked something else. Every
 * question is posted to the same address, so only its name and variables tell them apart.
 */
function variablesAskedWith(
	request: Request,
	question: string,
): Record<string, unknown> | null {
	if (!request.url().endsWith("/api/graphql")) {
		return null;
	}

	const asked = request.postDataJSON();
	return asked?.operationName === question ? asked.variables : null;
}

/**
 * Waits until every chart on the open category shows the selected window. Counting the frames
 * still loading is not enough on its own: before the first frame renders that count is zero too.
 */
async function waitUntilEveryChartOnPageHasLoaded(page: Page): Promise<void> {
	await page.locator("[data-widget-status]").first().waitFor();
	await expect(page.locator('[data-widget-status="loading"]')).toHaveCount(0, {
		timeout: 30_000,
	});
	await expect(
		page.locator('[data-widget-status="error"]'),
		"a chart on this category could not be loaded",
	).toHaveCount(0);
}

/**
 * Drives the dashboard's reporting window. The window lives in the `startDate` /
 * `endDate` query params (BaseMetricsView seeds its state from them and writes
 * them back on every picker change), so a range is applied by deep-linking and
 * reloading rather than by typing into the MUI date fields — the fields are
 * locale-formatted section inputs, which would make the spec depend on the
 * runner's locale.
 */
export class MetricsDateRange {
	constructor(public readonly page: Page) {}

	get toggle(): Locator {
		return this.page.getByTestId("dashboard-date-range-toggle");
	}

	private waitForMetricsRound(
		endpointFragment: string,
		windowParam: string,
	): Promise<Response> {
		return this.page.waitForResponse(
			(response) =>
				response.url().includes(endpointFragment) &&
				response.url().includes(windowParam),
			{ timeout: 30_000 },
		);
	}

	/** Waits for the answer to a question about a window, told by the first or the last day it asks for. */
	private waitForAnswer(
		question: string,
		variable: "from" | "day",
		day: string,
	): Promise<Response> {
		return this.page.waitForResponse(
			(response) =>
				variablesAskedWith(response.request(), question)?.[variable] === day,
			{ timeout: 30_000 },
		);
	}

	/**
	 * Applies the range and waits for the Work Item Age percentile fetch that the
	 * new window triggers, matching on the day actually asked for. Waiting on the
	 * request rather than on the rendered card is what makes the assertion that
	 * follows meaningful: it proves the app asked the backend to anchor at the
	 * selected day, so a card that then renders values cannot be showing a
	 * left-over response for the default (today-anchored) window.
	 */
	async apply(startDate: Date, endDate: Date): Promise<void> {
		await this.openRange(
			startDate,
			endDate,
			this.waitForAnswer(
				"WorkItemAgePercentiles",
				"day",
				formatLocalDate(endDate),
			),
		);
	}

	/**
	 * Same as {@link apply}, but waits on a caller-chosen REST endpoint. `apply` keys off
	 * the Work Item Age percentile fetch, which not every category asks for — a widget on
	 * another category needs its own request to wait for, or the wait would time out on a
	 * range that was in fact applied correctly.
	 */
	async applyAndWaitFor(
		startDate: Date,
		endDate: Date,
		endpointFragment: string,
	): Promise<void> {
		await this.openRange(
			startDate,
			endDate,
			this.waitForMetricsRound(
				endpointFragment,
				`endDate=${formatLocalDate(endDate)}`,
			),
		);
	}

	private async openRange(
		startDate: Date,
		endDate: Date,
		requested: Promise<Response>,
	): Promise<void> {
		const url = new URL(this.page.url());
		url.searchParams.set("startDate", formatLocalDate(startDate));
		url.searchParams.set("endDate", formatLocalDate(endDate));

		await this.page.goto(url.toString());
		await requested;
		await waitUntilEveryChartOnPageHasLoaded(this.page);
	}

	/** What the header itself says the window is: `dd MMM yyyy → dd MMM yyyy`. */
	get windowLabel(): Locator {
		return this.toggle;
	}

	/**
	 * Found by attribute rather than by role: while the popover is open, MUI marks the
	 * whole application root `aria-hidden`, and because this popover renders inside that
	 * root rather than in a portal, its own chips are hidden along with everything else.
	 * `getByRole` honours that and finds nothing.
	 */
	private get presetChips(): Locator {
		return this.page
			.locator("[role='button'][aria-pressed]")
			.filter({ hasText: /^Last \d+ days$/ });
	}

	presetChip(label: string): Locator {
		return this.presetChips.filter({ hasText: new RegExp(`^${label}$`) });
	}

	/**
	 * The presets live in a popover, and a popover puts a modal backdrop over the
	 * header — so the steppers cannot be reached until it is closed again.
	 */
	async open(): Promise<void> {
		await this.toggle.click();
		await this.presetChips.first().waitFor();
	}

	async close(): Promise<void> {
		await this.page.keyboard.press("Escape");
		await this.presetChips.first().waitFor({ state: "detached" });
	}

	/**
	 * Picks a named window and waits for the metrics round it triggers, keyed on the
	 * day the window starts. Every preset ends today, so the start is the only part
	 * that tells one preset's window from another's — waiting on the end would be
	 * satisfied by the window that was already showing.
	 */
	async selectPreset(label: string, expectedStart: Date): Promise<void> {
		const requested = this.waitForAnswer(
			"CycleTimePercentiles",
			"from",
			formatLocalDate(expectedStart),
		);

		await this.open();
		await this.presetChip(label).click();
		await requested;
		await this.close();
		await waitUntilEveryChartOnPageHasLoaded(this.page);
	}

	/** Picks a named window without waiting for its answers, so a test can watch the charts wait. */
	async selectPresetWithoutWaiting(label: string): Promise<void> {
		await this.open();
		await this.presetChip(label).click();
		await this.close();
	}

	/**
	 * Holds back every metrics answer for the window that starts on `start` until the returned
	 * function is called, so the time a chart spends waiting is long enough to see.
	 *
	 * The held requests are let through before the hold is lifted, not after: Playwright sends
	 * a request on by itself when the handler holding it is removed, so continuing it
	 * afterwards fails with "Route is already handled".
	 */
	async holdAnswersForWindowStarting(
		start: Date,
	): Promise<() => Promise<void>> {
		const startDay = formatLocalDate(start);
		const heldBack: Route[] = [];
		let released = false;
		const asksForMetrics = (url: URL) =>
			url.pathname.endsWith("/api/graphql") ||
			(url.pathname.includes("/metrics/") &&
				url.search.includes(`startDate=${startDay}`));
		// Every GraphQL question goes to one address, so only what it carries names its window.
		const isForThatWindow = (request: Request) =>
			!request.url().endsWith("/api/graphql") ||
			request.postDataJSON()?.variables?.from === startDay;
		const holdBack = async (route: Route) => {
			if (!isForThatWindow(route.request())) {
				await route.fallback();
				return;
			}
			if (released) {
				await route.continue();
				return;
			}
			heldBack.push(route);
		};

		await this.page.route(asksForMetrics, holdBack);

		return async () => {
			released = true;
			await Promise.all(heldBack.map((route) => route.continue()));
			await this.page.unroute(asksForMetrics, holdBack);
		};
	}

	stepBackwardButton(stepDays: number): Locator {
		return this.page.getByRole("button", {
			name: `Previous ${stepDays} days`,
			exact: true,
		});
	}

	stepForwardButton(stepDays: number): Locator {
		return this.page.getByRole("button", {
			name: `Next ${stepDays} days`,
			exact: true,
		});
	}

	/**
	 * Runs a burst of window clicks while listening for the Work Item Age percentiles, and
	 * returns the day each question about them asked for, which is the window's last day. What a caller reads off that
	 * list is which windows were fetched at all: only the one the burst settled on, or
	 * also the ones it passed through on the way.
	 *
	 * Showing one window fetches the period before it as well, for the trend arrows, so
	 * the list names more days than there were windows. It answers which days were asked
	 * for — not how many calls were made.
	 *
	 * Only calls issued after this starts listening are recorded, so a round still arriving
	 * for the window that was showing beforehand does not count against the burst.
	 * `settledEnd` is the day the burst is expected to land on: registering its wait up
	 * front is what keeps the listener alive long enough to have caught the intermediate
	 * calls, had there been any.
	 */
	async recordFetchedWindowsDuring(
		burst: () => Promise<void>,
		settledEnd: Date,
	): Promise<string[]> {
		const fetchedWindows: string[] = [];

		const record = (request: Request) => {
			const asked = variablesAskedWith(request, "WorkItemAgePercentiles");
			if (asked) {
				fetchedWindows.push(String(asked.day));
			}
		};

		const settled = this.waitForAnswer(
			"WorkItemAgePercentiles",
			"day",
			formatLocalDate(settledEnd),
		);

		this.page.on("request", record);
		try {
			await burst();
			await settled;
		} finally {
			this.page.off("request", record);
		}

		return fetchedWindows;
	}
}

export class WorkItemAgingReferenceLineSelector {
	private readonly widget: Locator;
	private readonly frame: MetricsWidget;

	constructor(
		public readonly page: Page,
		widgetId: string,
	) {
		this.frame = new MetricsWidget(page, widgetId, widgetId);
		this.widget = this.frame.Widget;
	}

	get chart(): Locator {
		return this.widget;
	}

	private toggle(name: string): Locator {
		return this.widget.getByRole("button", { name, exact: true });
	}

	get cycleTimeToggle(): Locator {
		return this.toggle("Cycle Time");
	}

	get workItemAgeToggle(): Locator {
		return this.toggle("Work Item Age");
	}

	/**
	 * Both percentile sources label their lines plainly `<n>%`, with no term in front: the toggle
	 * above the chart already says which population is showing, so the lines cannot be told apart
	 * by their text. Read the source from the toggle; the values themselves are pinned by the
	 * unit tests.
	 */
	get referenceLines(): Locator {
		return this.widget.locator("text").filter({ hasText: /^\d+%$/ });
	}

	private async isSelected(toggle: Locator): Promise<boolean> {
		await this.frame.waitUntilLoaded();
		return (await toggle.getAttribute("aria-pressed")) === "true";
	}

	async isCycleTimeSelected(): Promise<boolean> {
		return this.isSelected(this.cycleTimeToggle);
	}

	async isWorkItemAgeSelected(): Promise<boolean> {
		return this.isSelected(this.workItemAgeToggle);
	}

	async selectCycleTime(): Promise<void> {
		await this.frame.waitUntilLoaded();
		await this.cycleTimeToggle.click();
	}

	async selectWorkItemAge(): Promise<void> {
		await this.frame.waitUntilLoaded();
		await this.workItemAgeToggle.click();
	}

	async countReferenceLines(): Promise<number> {
		await this.frame.waitUntilLoaded();
		return this.referenceLines.count();
	}
}

export enum MetricsCategories {
	FlowOverview = "flow-overview",
	FlowMetrics = "flow-metrics",
	Predictability = "predictability",
	PortfolioAndFeatures = "portfolio",
}

export const MetricsWidgetNames = {
	WorkInProgressOverview: "Work In Progress Overview",
	SleRisk: "At Risk",
	FlowEfficiencyOverview: "Flow Efficiency Overview",
	BlockedItemsOverview: "Blocked Items Overview",
	StaleItemsOverview: "Stale Items Overview",
	FeaturesBeingWorkedOnOverview: "Features Being Worked On Overview",
	TotalWorkItemAgeOverview: "Total Work Item Age Overview",
	PredictabilityScoreOverview: "Predictability Score Overview",
	CycleTimePercentiles: "Cycle Time Percentiles",
	WorkItemAgePercentiles: "Work Item Age Percentiles",
	TotalThroughput: "Total Throughput",
	TotalArrivals: "Total Arrivals",
	CycleTimeScatterplot: "Cycle Time Scatterplot",
	WorkItemAgingChart: "Work Item Aging Chart",
	CumulativeStateTime: "Cumulative Time per State",
	LoadBalanceMatrix: "Load Balance Matrix",
	CycleTimeProcessBehaviourChart: "Cycle Time Process Behaviour Chart",
	ThroughputRunChart: "Throughput Run Chart",
	SimplifiedCumulativeFlowDiagram: "Simplified Cumulative Flow Diagram",
	ThroughputProcessBehaviourChart: "Throughput Process Behaviour Chart",
	WorkItemsInProgressOverTime: "Work Items In Progress Over Time",
	TotalWorkItemAgeOverTime: "Total Work Item Age Over Time",
	BlockedItemsOverTime: "Blocked Items Over Time",
	WorkInProgressProcessBehaviourChart:
		"Work In Progress Process Behaviour Chart",
	TotalWorkItemAgeProcessBehaviourChart:
		"Total Work Item Age Process Behaviour Chart",
	PredictabilityScoreDetails: "Predictability Score Details",
	PercentilesOverTime: "Percentiles Over Time",
	WithinSle: "Within SLE",
	WithinSleOverTime: "Within SLE Over Time",
	PbcOverTime: "PBC Over Time",
	WorkDistributionByFeature: "Work Distribution by Feature",
	FeatureSize: "Features Size",
	EstimationVsCycleTime: "Estimation vs. Cycle Time",
	FeatureSizeProcessBehaviourChart: "Features Size Process Behaviour Chart",
	FeatureSizePercentiles: "Features Size Percentiles",
};

/**
 * Drives the rule-based Blocked Items configuration in the shared Flow Metrics
 * Configuration group (team + portfolio settings). The blocked rule set reuses
 * the shared DeliveryRuleBuilder (third consumer, mirroring ForecastFilterEditor),
 * so the rule-row selectors match the builder's data-testids exactly.
 */
export class BlockedRuleConfigEditor {
	constructor(public readonly page: Page) {}

	get flowMetricsConfigurationHeader(): Locator {
		return this.page.getByText("Flow Metrics Configuration", { exact: true });
	}

	get enableCheckbox(): Locator {
		return this.page.getByLabel("Configure Blocked Work Items");
	}

	get builder(): Locator {
		// The settings page hosts two shared DeliveryRuleBuilder instances
		// (Forecast Filter + Blocked). Scope to the blocked one by its title.
		return this.page
			.getByTestId("delivery-rule-builder")
			.filter({ hasText: "as blocked where" });
	}

	get addRuleButton(): Locator {
		return this.builder.getByTestId("add-rule-button");
	}

	get ruleRows(): Locator {
		return this.builder.getByTestId("rule-row");
	}

	/**
	 * Removes any pre-existing rule rows so a freshly added rule is the sole
	 * blocked definition — makes the resulting blocked count fully attributable
	 * to the rule this test saves.
	 */
	async clearExistingRules(): Promise<void> {
		await expect
			.poll(
				async () => {
					const count = await this.ruleRows.count();
					if (count === 0) {
						return 0;
					}
					await this.builder
						.getByTestId("rule-delete-0")
						.click()
						.catch(() => {});
					return this.ruleRows.count();
				},
				{ timeout: 15_000 },
			)
			.toBe(0);
	}

	async enable(): Promise<void> {
		await expect
			.poll(
				async () => {
					if (!(await this.enableCheckbox.isVisible())) {
						await this.flowMetricsConfigurationHeader.click().catch(() => {});
						return false;
					}
					if (!(await this.enableCheckbox.isChecked())) {
						await this.enableCheckbox.check().catch(() => {});
					}
					return this.enableCheckbox.isChecked();
				},
				{ timeout: 15_000 },
			)
			.toBe(true);

		// The builder only renders once the config admin's rule schema resolves.
		await expect(this.builder).toBeVisible({ timeout: 15_000 });
	}

	async addFieldEqualsRule(
		fieldDisplayName: string,
		value: string,
	): Promise<void> {
		await this.addRuleButton.click();

		const ruleIndex = (await this.ruleRows.count()) - 1;

		await this.chooseFromSelect(
			this.builder.getByTestId(`rule-field-select-${ruleIndex}`),
			fieldDisplayName,
		);
		await this.chooseFromSelect(
			this.builder.getByTestId(`rule-operator-select-${ruleIndex}`),
			"Equals",
		);

		const valueInput = this.builder
			.getByTestId(`rule-value-input-${ruleIndex}`)
			.locator("input");

		// The settings form auto-saves on a debounce, and the "saved" indicator does
		// not flip to "saving" until the debounce fires — so a caller that navigates
		// as soon as it reads "saved" can leave before the value's save dispatches,
		// dropping it. Wait for the settings PUT that actually carries this rule value
		// before returning, so the saved blocked rule set is guaranteed to include it.
		const valuePersisted = this.page.waitForResponse(
			(response) => {
				const request = response.request();
				if (
					request.method() !== "PUT" ||
					!/\/levels\/1\/units\/\d+$/.test(response.url())
				) {
					return false;
				}
				try {
					const body = JSON.parse(request.postData() ?? "");
					const ruleSet = body.blockedRuleSetJson
						? JSON.parse(body.blockedRuleSetJson)
						: null;
					return Boolean(
						ruleSet?.conditions?.some(
							(condition: { value?: string }) => condition.value === value,
						),
					);
				} catch {
					return false;
				}
			},
			{ timeout: 15_000 },
		);

		await valueInput.fill(value);
		await expect(valueInput).toHaveValue(value);
		await valuePersisted;
	}

	/**
	 * Opens a MUI Select and picks an option, waiting for the option menu to
	 * detach so its (invisible) backdrop cannot intercept the next click.
	 */
	private async chooseFromSelect(
		trigger: Locator,
		optionName: string,
	): Promise<void> {
		await trigger.click();
		await this.page
			.getByRole("option", { name: optionName, exact: true })
			.click();
		await this.page
			.getByRole("listbox")
			.waitFor({ state: "detached" })
			.catch(() => {});
	}
}

export class MetricsPage {
	page: Page;

	categoryWidgets: Record<MetricsCategories, [string, string][]> = {
		[MetricsCategories.FlowOverview]: [
			["Work In Progress Overview", "wipOverview"],
			["At Risk", "sleRisk"],
			["Flow Efficiency Overview", "flowEfficiency"],
			["Blocked Items Overview", "blockedOverview"],
			["Stale Items Overview", "staleOverview"],
			["Features Being Worked On Overview", "featuresWorkedOnOverview"],
			["Total Work Item Age Overview", "totalWorkItemAge"],
			["Predictability Score Overview", "predictabilityScore"],
			["Cycle Time Percentiles", "percentiles"],
			["Within SLE", "withinSle"],
			["Work Item Age Percentiles", "workItemAgePercentiles"],
			["Total Throughput", "totalThroughput"],
			["Total Arrivals", "totalArrivals"],
			["Features Size Percentiles", "featureSizePercentiles"],
		],
		[MetricsCategories.FlowMetrics]: [
			["Cycle Time Scatterplot", "cycleScatter"],
			["Work Item Aging Chart", "aging"],
			["Cumulative Time per State", "stateTimeCumulative"],
			["Throughput Run Chart", "throughput"],
			["Work Items In Progress Over Time", "wipOverTime"],
			["Total Work Item Age Over Time", "totalWorkItemAgeOverTime"],
			["Arrivals Run Chart", "arrivals"],
			["Simplified Cumulative Flow Diagram", "stacked"],
			["Load Balance Matrix", "loadBalanceMatrix"],
			["Blocked Items Over Time", "blockedCountHistory"],
		],
		[MetricsCategories.Predictability]: [
			["Predictability Score Details", "predictabilityScoreDetails"],
			["Percentiles Over Time", "percentilesOverTime"],
			["Within SLE Over Time", "withinSleOverTime"],
			["PBC Over Time", "pbcOverTime"],
			["Throughput Process Behaviour Chart", "throughputPbc"],
			["Arrivals Process Behaviour Chart", "arrivalsPbc"],
			["Work In Progress Process Behaviour Chart", "wipPbc"],
			["Total Work Item Age Process Behaviour Chart", "totalWorkItemAgePbc"],
			["Cycle Time Process Behaviour Chart", "cycleTimePbc"],
			["Features Size Process Behaviour Chart", "featureSizePbc"],
		],
		[MetricsCategories.PortfolioAndFeatures]: [
			["Work Distribution by Feature", "workDistribution"],
			["Features Size", "featureSize"],
			["Estimation vs. Cycle Time", "estimationVsCycleTime"],
		],
	};

	constructor(page: Page, mode: "team" | "portfolio") {
		this.page = page;

		// Remove Features being worked on if we're on the portfolio Level
		if (mode === "portfolio") {
			this.categoryWidgets[MetricsCategories.PortfolioAndFeatures] =
				this.categoryWidgets[MetricsCategories.PortfolioAndFeatures].filter(
					([name]) => name !== MetricsWidgetNames.FeaturesBeingWorkedOnOverview,
				);
		}

		// A Team has no Features Size Process Behaviour Chart: that chart tracks whole Features, which only a Portfolio owns
		if (mode === "team") {
			this.categoryWidgets[MetricsCategories.Predictability] =
				this.categoryWidgets[MetricsCategories.Predictability].filter(
					([name]) =>
						name !== MetricsWidgetNames.FeatureSizeProcessBehaviourChart,
				);
		}
	}

	async switchCategory(
		categoryName: MetricsCategories,
	): Promise<MetricsWidget[]> {
		await this.page.getByTestId(`category-chip-${categoryName}`).click();
		await this.waitUntilEveryChartHasLoaded();
		return this.getAvailableWidgets(categoryName);
	}

	getAvailableWidgets(category: MetricsCategories): MetricsWidget[] {
		return this.categoryWidgets[category].map(
			([name, widgetId]) => new MetricsWidget(this.page, name, widgetId),
		);
	}

	async waitUntilEveryChartHasLoaded(): Promise<void> {
		await waitUntilEveryChartOnPageHasLoaded(this.page);
	}

	async getWidgetByName(
		name: string,
		availableWidgets: MetricsWidget[],
	): Promise<MetricsWidget> {
		const widget = availableWidgets.find((widget) => widget.Name === name);

		if (!widget) {
			throw new Error(`Widget with name ${name} not found`);
		}

		return widget;
	}
}
