import type { Locator, Page } from "@playwright/test";
import { WorkItemsDialog } from "../metrics/WorkItemsDialog";
import { type LinkedText, readLinkedText } from "./LinkedText";

/** One row of an item list as a reader sees it. A column the list does not have is null. */
export type ItemRow = {
	name: LinkedText;
	/** One line per progress bar: its title and what is printed on the bar. */
	progress: string[] | null;
	parent: LinkedText | null;
	warnings: string;
	/** What the Active Work icon says when the pointer rests on it. */
	activeWork: string | null;
	forecastedStart: string;
	forecastedCompletion: string;
	state: string;
};

const onOneLine = (text: string): string =>
	text
		.split("\n")
		.map((line) => line.trim())
		.filter(Boolean)
		.join(" | ");

/**
 * The list of items that a unit's page and the Features page share: a search box, a switch that hides completed items,
 * and one row per item.
 */
export class ItemListView {
	constructor(private readonly page: Page) {}

	private get list(): Locator {
		return this.page.locator(".MuiTableContainer-root").filter({
			has: this.hideCompletedSwitch,
		});
	}

	private get hideCompletedSwitch(): Locator {
		return this.page.getByTestId("hide-completed-features-toggle");
	}

	private get searchBox(): Locator {
		return this.list.getByRole("textbox", { name: /^Search / });
	}

	get rows(): Locator {
		return this.list.locator(".MuiDataGrid-row");
	}

	/** The rows, or the sentence that takes their place, are on screen. */
	async waitUntilShown(): Promise<ItemListView> {
		await this.rows.or(this.placeOfNoRows).first().waitFor();
		return this;
	}

	private get placeOfNoRows(): Locator {
		return this.list.locator(".MuiDataGrid-overlay");
	}

	/** What the list says instead of rows, or an empty text while it shows rows. */
	async sentenceInsteadOfRows(): Promise<string> {
		return (await this.rows.count()) === 0
			? onOneLine(await this.placeOfNoRows.first().innerText())
			: "";
	}

	/** Lists the completed items too; a reader finds them hidden at first. */
	async showCompleted(): Promise<void> {
		const input = this.hideCompletedSwitch.getByRole("switch");
		if (await input.isChecked()) await input.click();
	}

	async search(text: string): Promise<void> {
		await this.searchBox.fill(text);
	}

	/** The name of the search box, which carries the level's own word for its items. */
	async searchBoxName(): Promise<string> {
		return (await this.searchBox.getAttribute("aria-label")) ?? "";
	}

	/** The row of the item with this reference; its name starts with it. */
	rowOf(reference: string): Locator {
		return this.rows.filter({
			has: this.page.locator('[data-field="name"]', {
				hasText: new RegExp(
					String.raw`^\s*${reference.replaceAll(/[.*+?^${}()|[\]\\]/g, String.raw`\$&`)}(:|\s*$)`,
				),
			}),
		});
	}

	async readRow(row: Locator): Promise<ItemRow> {
		const cell = (field: string): Locator =>
			row.locator(`[role="gridcell"][data-field="${field}"]`);
		const has = async (field: string): Promise<boolean> =>
			(await cell(field).count()) > 0;
		return {
			name: await readLinkedText(cell("name")),
			progress: (await has("progress"))
				? await this.readProgress(cell("progress"))
				: null,
			parent: (await has("parent"))
				? await readLinkedText(cell("parent"))
				: null,
			warnings:
				(await cell("warnings")
					.getByRole("button")
					.first()
					.getAttribute("aria-label")) ?? "",
			activeWork: (await has("activeWork"))
				? await this.tooltipOf(cell("activeWork").getByRole("button"))
				: null,
			forecastedStart: onOneLine(await cell("startForecast").innerText()),
			forecastedCompletion: await this.readCompletion(cell("forecasts")),
			state: onOneLine(await cell("state").innerText()),
		};
	}

	private async readProgress(cell: Locator): Promise<string[]> {
		const bars = cell.locator(".MuiLinearProgress-root").locator("xpath=../..");
		return (await bars.allInnerTexts()).map(onOneLine);
	}

	/** Where there is no date the cell says so, and its tooltip says why. */
	private async readCompletion(cell: Locator): Promise<string> {
		const text = onOneLine(await cell.innerText());
		const noDate = cell.getByText("Cannot forecast", { exact: true });
		return (await noDate.count()) > 0
			? `${text} (${await this.tooltipOf(noDate)})`
			: text;
	}

	private async tooltipOf(element: Locator): Promise<string> {
		await element.hover();
		// biome-ignore lint/plugin: The tooltip before it was waited away, so the hovered element's is the only one open.
		const tooltip = this.page.getByRole("tooltip");
		await tooltip.waitFor();
		const text = onOneLine(await tooltip.innerText());
		await this.page.mouse.move(0, 0);
		await tooltip.waitFor({ state: "detached" });
		return text;
	}

	/** The button beside a progress bar's title that opens the items below; absent where nothing can be opened. */
	detailsButtonOf(reference: string): Locator {
		return this.rowOf(reference)
			.locator('[data-field="progress"]')
			.locator(".MuiTypography-body2")
			.getByRole("button");
	}

	async openDetailsOf(reference: string): Promise<WorkItemsDialog> {
		await this.detailsButtonOf(reference).click();
		return new WorkItemsDialog(this.page).waitUntilLoaded();
	}
}
