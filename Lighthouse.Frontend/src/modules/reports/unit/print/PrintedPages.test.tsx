import { render } from "@testing-library/react";
import { expect, it } from "vitest";
import { theSheetsOf } from "../../../../tests/PrintedMetricsReportKit";
import PrintedPages from "./PrintedPages";

it("The notes follow a report on its last sheet, unless it asks for a sheet of their own", () => {
	const note = {
		id: 1,
		text: "Two people were away.",
		createdOn: "2026-10-01",
		lastEditedOn: null,
		authorDisplayName: null,
		canModify: false,
	};
	render(
		<PrintedPages
			report={{ name: "Engagement start", notesInPdf: "WITHOUT_NAMES" }}
			notes={[note]}
			ownerLine="Team Checkout"
			daysCovered="June"
			producedAt={0}
		>
			<p>The panels</p>
		</PrintedPages>,
	);

	const sheets = theSheetsOf(document.body);

	expect(sheets).toHaveLength(1);
	expect(sheets[0].text).toContain("The panels Notes Two people were away.");
});
