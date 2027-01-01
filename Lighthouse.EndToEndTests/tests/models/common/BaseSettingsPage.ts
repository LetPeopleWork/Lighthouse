import { expect, type Locator, type Page } from "@playwright/test";
import type { BaseWizard } from "./BaseWizard";
import { BoardWizard } from "./BoardWizard";
import { CsvUploadWizard } from "./CsvUploadWizard";

export abstract class BaseSettingsPage<T> {
	// Most wizards are named "Select <system> <what>", so the button follows from the two arguments.
	// The others are named after what they read, as in DataRetrievalWizardRegistry.
	private static readonly wizardButtonNames: Record<string, string> = {
		ServiceNow: "Select Visual Task Board",
		"Kanban as Code": "Select Workflow",
	};

	page: Page;
	createPageHandler: (page: Page) => T;

	constructor(page: Page, createPageHandler: (page: Page) => T) {
		this.page = page;
		this.createPageHandler = createPageHandler;
	}

	async selectWizard(
		workTrackingSystemType: string,
		wizardType: "File",
	): Promise<CsvUploadWizard<T>>;

	async selectWizard(
		workTrackingSystemType: string,
		wizardType?: "Board" | "Team" | "Workflow",
	): Promise<BoardWizard<T>>;

	async selectWizard(
		workTrackingSystemType: string,
		wizardType: "Board" | "Team" | "Workflow" | "File" = "Board",
	): Promise<BaseWizard<T>> {
		const buttonName =
			BaseSettingsPage.wizardButtonNames[workTrackingSystemType] ??
			`Select ${workTrackingSystemType} ${wizardType}`;

		await this.page.getByRole("button", { name: buttonName }).click();

		if (wizardType === "File") {
			return new CsvUploadWizard(this.page, this.createPageHandler);
		}
		return new BoardWizard(this.page, this.createPageHandler, wizardType);
	}

	/** The connection the unit uses, chosen from those the signed-in person may pick. */
	get connectionSelect(): Locator {
		return this.page.getByRole("combobox", { name: /^Select / }).first();
	}

	/** Opens the choice of connections and leaves it open. */
	async openConnectionChoice(): Promise<void> {
		await this.connectionSelect.click();
		await this.page.getByRole("listbox").waitFor();
	}

	async offeredConnections(): Promise<string[]> {
		await this.openConnectionChoice();
		const names = await this.page.getByRole("option").allInnerTexts();
		await this.page.keyboard.press("Escape");
		return names;
	}

	async chooseConnection(name: string): Promise<void> {
		await this.openConnectionChoice();
		await this.page.getByRole("option", { name, exact: true }).click();
	}

	async setDataRetrievalValue(
		dataRetrievalValue: string,
		dataRetrievalKey: string,
	): Promise<void> {
		await this.page.getByLabel(dataRetrievalKey).fill(dataRetrievalValue);
	}

	async getDataRetrievalValue(dataRetrievalKey: string): Promise<string> {
		return (
			(await this.page
				.getByLabel(dataRetrievalKey, { exact: true })
				.inputValue()) ?? ""
		);
	}

	/**
	 * Ticks exactly these types and unticks every other type the level offers on the
	 * unit's connection. A type the connection's mapping does not list cannot be ticked:
	 * a System Admin adds it under Organization > Connection mapping first.
	 */
	async selectWorkItemTypes(workItemTypes: string[]): Promise<void> {
		const choices = this.workItemTypesSection.getByRole("checkbox");
		await expect(choices.first()).toBeVisible();

		const offered = await this.workItemTypesSection
			.locator("label")
			.allTextContents();
		const missing = workItemTypes.filter((type) => !offered.includes(type));
		if (missing.length > 0) {
			throw new Error(
				`Cannot tick ${missing.join(", ")}: the connection's mapping offers only ${offered.join(", ")}. Add the type with addMappedType (tests/helpers/api/connectionMappings.ts) before opening the unit.`,
			);
		}

		for (const type of offered.filter((t) => workItemTypes.includes(t))) {
			await this.workItemTypeCheckbox(type).setChecked(true);
		}
		for (const type of offered.filter((t) => !workItemTypes.includes(t))) {
			await this.workItemTypeCheckbox(type).setChecked(false);
		}
	}

	/** The names of the types the types section offers, ticked or not. */
	async offeredWorkItemTypes(): Promise<string[]> {
		await expect(
			this.workItemTypesSection.getByRole("checkbox").first(),
		).toBeVisible();
		return this.workItemTypesSection.locator("label").allTextContents();
	}

	workItemTypeCheckbox(workItemType: string): Locator {
		return this.workItemTypesSection.getByRole("checkbox", {
			name: workItemType,
			exact: true,
		});
	}

	/** The types section: the checkboxes of the types the connection maps onto this unit's level. */
	get workItemTypesSection(): Locator {
		return this.page
			.getByRole("heading", { name: "Work Item Types", exact: true, level: 6 })
			.locator('xpath=ancestor::div[contains(@class,"MuiCard-root")][1]');
	}

	async removeChipItem(itemText: string): Promise<void> {
		const chip = this.page.locator(".MuiChip-root", { hasText: itemText });
		await chip.locator(".MuiChip-deleteIcon").click();
	}

	async addState(
		state: string,
		stateCategory: "To Do" | "Doing" | "Done",
	): Promise<void> {
		await this.page.getByLabel(`New ${stateCategory} States`).fill(state);
		await this.page.keyboard.press("Enter");

		// Reset the input field
		await this.page.keyboard.press("Escape");
	}

	async removeState(state: string): Promise<void> {
		await this.removeChipItem(state);
	}

	async getWorkItemTypes(): Promise<string[]> {
		const ticked = this.workItemTypesSection.locator(
			"label:has(input:checked)",
		);
		return ticked.allTextContents();
	}

	async getItemsFromStateSubsection(
		subsectionTitle: string,
	): Promise<string[]> {
		// Find the h6 heading with the subsection title
		const subsectionHeading = this.page.getByRole("heading", {
			name: subsectionTitle,
			exact: true,
			level: 6,
		});

		// Navigate to the parent container that holds the chips for this subsection
		// The chips are in a sibling div after the h6
		const subsectionContainer = subsectionHeading.locator(".."); // Go to parent div

		// Get chips only from this specific subsection
		const chipLabels = subsectionContainer.locator(".MuiChip-label");

		return chipLabels.allTextContents();
	}

	async getToDoStates(): Promise<string[]> {
		return this.getItemsFromStateSubsection("To Do");
	}

	async getDoingStates(): Promise<string[]> {
		return this.getItemsFromStateSubsection("Doing");
	}

	async getDoneStates(): Promise<string[]> {
		return this.getItemsFromStateSubsection("Done");
	}

	getState(state: string): Locator {
		return this.page.getByRole("button", { name: state, exact: true });
	}

	async resetStates(
		existingStates: { toDo: string[]; doing: string[]; done: string[] },
		newStates: { toDo: string[]; doing: string[]; done: string[] },
	) {
		for (const state of existingStates.toDo
			.concat(existingStates.doing)
			.concat(existingStates.done)) {
			await this.removeState(state);
		}

		for (const state of newStates.toDo) {
			await this.addState(state, "To Do");
		}

		for (const state of newStates.doing) {
			await this.addState(state, "Doing");
		}

		for (const state of newStates.done) {
			await this.addState(state, "Done");
		}
	}
}
