import { screen, waitFor } from "@testing-library/react";
import userEvent, { type UserEvent } from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import {
	aReportsApi,
	aTemplateList,
	enterName,
	LIGHTSPEED,
	renderWithReports,
} from "../../../../tests/ReportsTestKit";
import {
	closeThePicker,
	openThePicker,
	press,
	theRenamedTerms,
	theSectionsInTheReport,
} from "../../../../tests/SectionsOfAMadeUpType";
import ReportWizard from "./ReportWizard";

/** The picker is a dialog over the wizard's own: closing it must leave the wizard, and the keyboard, where they were. */

vi.mock("../../../../services/TerminologyContext", async (importOriginal) => ({
	...(await importOriginal<
		typeof import("../../../../services/TerminologyContext")
	>()),
	useTerminology: () => theRenamedTerms(),
}));

vi.mock(
	"../../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => vi.fn(),
	}),
);

const goOn = async (user: UserEvent) => {
	const next = await screen.findByRole("button", { name: "Next" });
	await waitFor(() => expect(next).toBeEnabled());
	await user.click(next);
};

const atTheSectionsOfANewReport = async () => {
	const user = userEvent.setup();
	const onClose = vi.fn();
	renderWithReports(<ReportWizard owner={LIGHTSPEED} onClose={onClose} />, {
		reportsApi: aReportsApi({
			getTemplates: vi.fn().mockResolvedValue(aTemplateList()),
		}),
	});
	await goOn(user);
	await goOn(user);
	await screen.findByRole("textbox", { name: "Name" });
	return { user, onClose };
};

describe("the picker of sections in the wizard of a new report", () => {
	it("closes alone on Escape: the wizard stays, with what was entered", async () => {
		const { user, onClose } = await atTheSectionsOfANewReport();
		await enterName("Since August");
		await press(user, "Remove Open Work");
		const sections = theSectionsInTheReport();
		await openThePicker(user);

		await user.keyboard("{Escape}");

		expect(onClose).not.toHaveBeenCalled();
		await waitFor(() =>
			expect(screen.queryByRole("button", { name: "Done" })).toBeNull(),
		);
		expect(screen.getByRole("textbox", { name: "Name" })).toHaveValue(
			"Since August",
		);
		expect(sections).not.toContain("Open Work");
		expect(theSectionsInTheReport()).toEqual(sections);
	});

	it("gives the keyboard back to 'Add sections' after Done", async () => {
		const { user } = await atTheSectionsOfANewReport();
		await openThePicker(user);

		await closeThePicker(user);

		await waitFor(() =>
			expect(
				screen.getByRole("button", { name: "Add sections" }),
			).toHaveFocus(),
		);
	});
});
