import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { ILicenseStatus } from "../../../../../models/ILicenseStatus";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../../../tests/renderWithQueryClient";
import type { SectionsContext } from "../sections/reportTypeSections";
import ChartSettingsPanel from "./ChartSettingsPanel";
import type { MetricsReportDraft } from "./metricsReportDraft";

const context = {
	getTerm: (key: string) => key,
	unit: { id: 7, level: 1 },
	templates: {
		templates: [
			{
				templateKey: "metrics",
				charts: [
					{ key: "cycle-time-scatterplot", settings: ["namedCycleTime"] },
				],
			},
		],
	},
} as unknown as SectionsContext;

const draftNaming = (namedCycleTime: number | null) =>
	({
		sections: [
			{
				id: "s1",
				chart: "cycle-time-scatterplot",
				settings: { namedCycleTime },
			},
		],
	}) as unknown as MetricsReportDraft;

const aPanel = ({
	getUnit = vi.fn().mockResolvedValue({ id: 7, systemWIPLimit: 0 }),
	isPremium = true,
	namedCycleTime = null as number | null,
} = {}) => {
	const services = createMockApiServiceContext({});
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={{
				...services,
				unitService: {
					...services.unitService,
					getUnit,
					getUnitSettings: vi.fn().mockResolvedValue({
						cycleTimeDefinitions: [{ id: 4, name: "Lead Time" }],
					}),
				},
				licensingService: {
					...services.licensingService,
					getLicenseStatus: vi.fn().mockResolvedValue({
						canUsePremiumFeatures: isPremium,
					} as ILicenseStatus),
				},
			}}
		>
			<ChartSettingsPanel
				sectionId="s1"
				draft={draftNaming(namedCycleTime)}
				onChange={vi.fn()}
				context={context}
				disabled={false}
			/>
		</ApiServiceContext.Provider>,
	);
	return getUnit;
};

describe("The settings of a section that depend on the unit", () => {
	it("show that the unit is still on its way", () => {
		aPanel({ getUnit: vi.fn(() => new Promise(() => {})) });

		expect(
			screen.getByRole("progressbar", { name: "Loading" }),
		).toBeInTheDocument();
		expect(screen.queryByRole("combobox")).toBeNull();
	});

	it("say that the unit could not be loaded, and ask again on Retry", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		const getUnit = aPanel({
			getUnit: vi.fn().mockRejectedValue(new Error("no")),
		});

		expect(await screen.findByText("Could not load.")).toBeInTheDocument();
		await userEvent.click(screen.getByRole("button", { name: "Retry" }));

		await vi.waitFor(() => expect(getUnit).toHaveBeenCalledTimes(2));
	});

	it.each([
		["that no longer exists", true, 99, "No longer exists"],
		["without a Premium licence", false, 4, "Needs a Premium licence"],
	])(
		"show what stands for a stored Cycle Time %s",
		async (_what, isPremium, namedCycleTime, shown) => {
			aPanel({ isPremium, namedCycleTime });

			expect(await screen.findByRole("combobox")).toHaveTextContent(shown);
		},
	);
});
