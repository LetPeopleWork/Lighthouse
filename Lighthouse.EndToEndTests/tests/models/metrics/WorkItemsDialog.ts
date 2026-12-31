import type { Locator, Page } from "@playwright/test";
import { type LinkedText, readTableRows } from "../common/LinkedText";

export class WorkItemsDialog {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	async close(): Promise<void> {
		// Scoped to the dialog on purpose: the accessible-name match is a case-insensitive
		// substring, and the feature size scatter plot behind this dialog renders a "Closed Date"
		// toggle that an unscoped lookup would find as well.
		await this.dialog.getByRole("button", { name: "Close" }).click();
	}

	get enlargeButton(): Locator {
		return this.dialog.getByRole("button", { name: "Enlarge" });
	}

	get dialog(): Locator {
		return this.page.getByRole("dialog");
	}

	get title(): Locator {
		// The DialogTitle renders the "{context} Completed" / "{context} Started"
		// heading that identifies which widget's data set is on screen.
		return this.dialog.locator(".MuiDialogTitle-root");
	}

	get rows(): Locator {
		return this.dialog.locator(".MuiDataGrid-row");
	}

	async countRows(): Promise<number> {
		return this.rows.count();
	}

	/**
	 * A column found by what its header says, never by where it stands: each context orders its own
	 * columns, and a reader can reorder them.
	 */
	columnHeader(name: string | RegExp): Locator {
		return this.dialog.getByRole("columnheader", { name });
	}

	/** The cell under the named column on the row whose ID is exactly `reference`. */
	async cellIn(
		columnName: string | RegExp,
		reference: string,
	): Promise<Locator> {
		const columnIndex =
			await this.columnHeader(columnName).getAttribute("aria-colindex");
		const exactly = new RegExp(
			`^${reference.replaceAll(/[.*+?^${}()|[\]\\]/g, "\\$&")}$`,
		);
		return this.rows
			.filter({
				has: this.page.locator('[data-field="referenceId"]', {
					hasText: exactly,
				}),
			})
			.locator(`[role="gridcell"][aria-colindex="${columnIndex}"]`);
	}

	/** Every cell under the named column, one per row on screen. */
	async cellsIn(columnName: string | RegExp): Promise<Locator> {
		const columnIndex =
			await this.columnHeader(columnName).getAttribute("aria-colindex");
		return this.rows.locator(
			`[role="gridcell"][aria-colindex="${columnIndex}"]`,
		);
	}

	/** Opens the grid's own list of every column it can show, from the Name column's menu. */
	async openManageColumns(): Promise<void> {
		await this.dialog
			.getByRole("columnheader", { name: "Name", exact: true })
			.hover();
		await this.dialog
			.getByRole("button", { name: "Name column menu", exact: true })
			.click();
		await this.page
			.getByRole("menuitem", { name: "Manage columns", exact: true })
			.click();
	}

	/** Shows a column the dialog offers but does not show at first. */
	async showColumn(name: string): Promise<void> {
		await this.openManageColumns();
		await this.page.getByRole("checkbox", { name, exact: true }).check();
		await this.title.click();
		await this.columnHeader(name).waitFor();
	}

	/** The answer has arrived: rows, the sentence for none, the line about hidden items, or the failure. */
	async waitUntilLoaded(): Promise<WorkItemsDialog> {
		await this.rows
			.or(this.sentenceForNoItems)
			.or(this.hiddenItemsLine)
			.or(this.dialog.getByText(/couldn't be loaded/))
			.first()
			.waitFor();
		return this;
	}

	get sentenceForNoItems(): Locator {
		return this.dialog.getByText("No items to display", { exact: true });
	}

	/** Counts the items the reader may not open, without naming them. */
	get hiddenItemsLine(): Locator {
		return this.dialog.getByText(/^\d+ more .+ you can't open$/);
	}

	/** Every row with what it shows under each column on screen. */
	async readRows(): Promise<Record<string, LinkedText>[]> {
		return readTableRows(
			this.dialog.locator('[role="columnheader"][data-field]'),
			this.rows,
		);
	}

	get timeInStateColumnHeader(): Locator {
		return this.page.getByRole("columnheader", { name: "Time in State" });
	}

	get timeInStateCells(): Locator {
		return this.page.getByRole("gridcell").filter({ hasText: /\bin\b/ });
	}

	async getTimeInStateBadges(): Promise<string[]> {
		const grid = this.page.getByRole("grid");
		const cells = grid.getByRole("gridcell").filter({ hasText: /d in / });
		return cells.allInnerTexts();
	}

	async sortByTimeInState(): Promise<void> {
		await this.timeInStateColumnHeader.click();
	}

	staleTimeInStateBadgeFor(workItemReference: string): Locator {
		return (
			this.page
				.getByRole("row")
				// biome-ignore lint/plugin: Not used by any spec yet. Scope the row to the dialog's table when it gets a caller.
				.filter({ hasText: workItemReference })
				.getByTestId("time-in-state-stale")
		);
	}

	async countStaleTimeInStateBadges(): Promise<number> {
		return this.page.getByTestId("time-in-state-stale").count();
	}
}
