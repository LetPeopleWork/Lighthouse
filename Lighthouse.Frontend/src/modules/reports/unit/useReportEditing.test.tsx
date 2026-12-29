import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect, it, vi } from "vitest";
import {
	aRefusal,
	aReportsApi,
	LIGHTSPEED,
	renderWithReports,
} from "../../../tests/ReportsTestKit";
import { useReportEditing } from "./useReportEditing";

const AListThatEdits = () => {
	const { ask, element } = useReportEditing(LIGHTSPEED);
	return (
		<>
			<button type="button" onClick={() => ask({ id: 5 })}>
				Edit
			</button>
			{element}
		</>
	);
};

it("says that the reader may not see the report, instead of offering to try again, and opens nothing", async () => {
	renderWithReports(<AListThatEdits />, {
		reportsApi: aReportsApi({
			getReport: vi.fn().mockRejectedValue(aRefusal(403, "not-allowed")),
		}),
	});

	await userEvent.click(screen.getByRole("button", { name: "Edit" }));

	expect(await screen.findByRole("alert")).toHaveTextContent(
		/^You don't have access to this report\.$/,
	);
	expect(screen.queryByRole("dialog")).toBeNull();
});
