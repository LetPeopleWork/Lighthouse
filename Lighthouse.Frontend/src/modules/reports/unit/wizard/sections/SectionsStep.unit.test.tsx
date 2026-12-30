import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	aDraftWith,
	withRepeatingSections,
} from "../../../../../tests/SectionsOfAMadeUpType";
import type { IReportOwner } from "../../../models/Report";
import SectionsStep from "./SectionsStep";

const drawFor = (owner?: IReportOwner) => {
	const useUnitContext = vi.fn(() => ({ getTerm: () => "Said by the unit" }));
	render(
		<SectionsStep
			type={{ ...withRepeatingSections, useUnitContext }}
			owner={owner}
			ownerName=""
			templates={{
				today: "2026-10-02",
				earliestStart: null,
				minimumLengthDays: 14,
				templates: [],
			}}
			draft={aDraftWith("ct-spread")}
			onChange={vi.fn()}
			notesInPdf="NONE"
			onNotesInPdfChange={vi.fn()}
			disabled={false}
		/>,
	);
	return useUnitContext;
};

describe("what a type asks about the unit before it names its sections", () => {
	it("is asked for the unit of the report, and names them", () => {
		const unit = { level: 1, id: 7 };

		expect(drawFor(unit)).toHaveBeenCalledWith(unit);
		expect(screen.getByText("Said by the unit Spread")).toBeVisible();
	});

	it("is not asked while no unit is picked", () => {
		expect(drawFor()).not.toHaveBeenCalled();
		expect(screen.getByText(/Spread$/)).toBeVisible();
	});
});
