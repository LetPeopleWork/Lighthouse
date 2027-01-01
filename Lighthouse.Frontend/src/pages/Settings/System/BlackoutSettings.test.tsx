import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { IBlackoutPeriod } from "../../../models/BlackoutPeriod";
import type { IRecurringBlackoutRule } from "../../../models/RecurringBlackoutRule";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockOrganisationApi,
} from "../../../tests/MockApiServiceProvider";
import BlackoutSettings from "./BlackoutSettings";

const getMockPeriod = (
	overrides?: Partial<IBlackoutPeriod>,
): IBlackoutPeriod => ({
	id: 1,
	start: "2026-01-01",
	end: "2026-01-05",
	description: "New Year",
	...overrides,
});

const getMockRule = (
	overrides?: Partial<IRecurringBlackoutRule>,
): IRecurringBlackoutRule => ({
	id: 1,
	weekdays: ["Saturday", "Sunday"],
	intervalWeeks: 2,
	start: "2026-01-03",
	end: null,
	description: "Sprint weekends",
	summary: "Every Saturday, Sunday — every 2 weeks — from 2026-01-03 — no end",
	...overrides,
});

const renderComponent = (
	organisationApi: ReturnType<typeof createMockOrganisationApi>,
	isPremium = true,
) => {
	const mockContext = createMockApiServiceContext({
		organisationApi,
	});

	const queryClient = new QueryClient({
		defaultOptions: {
			queries: { retry: false },
			mutations: { retry: false },
		},
	});

	return render(
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider value={mockContext}>
				<TerminologyProvider>
					<BlackoutSettings isPremium={isPremium} />
				</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
};

describe("BlackoutSettings", () => {
	afterEach(() => {
		vi.clearAllMocks();
		vi.restoreAllMocks();
	});

	it("shows a single empty-state row when both lists are empty", async () => {
		const organisationApi = createMockOrganisationApi();

		renderComponent(organisationApi);

		await waitFor(() => {
			expect(
				screen.getByText("No blackout periods or recurring rules configured."),
			).toBeVisible();
		});
	});

	it("disables both add buttons and hides row actions when not premium", async () => {
		const organisationApi = createMockOrganisationApi();
		organisationApi.getBlackoutPeriods = vi
			.fn()
			.mockResolvedValue([getMockPeriod()]);
		organisationApi.getRecurringBlackoutRules = vi
			.fn()
			.mockResolvedValue([getMockRule()]);

		renderComponent(organisationApi, false);

		await waitFor(() => {
			expect(screen.getByTestId("add-blackout-period-button")).toBeDisabled();
		});

		expect(
			screen.getByTestId("add-recurring-blackout-rule-button"),
		).toBeDisabled();
		expect(screen.queryByTestId("edit-blackout-1")).not.toBeInTheDocument();
		expect(screen.queryByTestId("delete-blackout-1")).not.toBeInTheDocument();
		expect(
			screen.queryByTestId("edit-recurring-blackout-1"),
		).not.toBeInTheDocument();
		expect(
			screen.queryByTestId("delete-recurring-blackout-1"),
		).not.toBeInTheDocument();
	});

	it("shows a single info alert about premium when not premium", async () => {
		const organisationApi = createMockOrganisationApi();

		renderComponent(organisationApi, false);

		await waitFor(() => {
			expect(screen.getByText(/requires a premium license/)).toBeVisible();
		});
	});

	it("requires both dates before creating a one-off period", async () => {
		const organisationApi = createMockOrganisationApi();

		renderComponent(organisationApi);

		await waitFor(() => {
			expect(
				screen.getByTestId("add-blackout-period-button"),
			).not.toBeDisabled();
		});

		fireEvent.click(screen.getByTestId("add-blackout-period-button"));

		await waitFor(() => {
			expect(screen.getByRole("dialog")).toBeVisible();
		});

		fireEvent.click(screen.getByTestId("save-blackout-period"));

		await waitFor(() => {
			expect(
				screen.getByText("Start and end dates are required."),
			).toBeVisible();
		});

		expect(organisationApi.createBlackoutPeriod).not.toHaveBeenCalled();
	});

	it("validates the one-off period start is on or before end", async () => {
		const organisationApi = createMockOrganisationApi();

		renderComponent(organisationApi);

		await waitFor(() => {
			expect(
				screen.getByTestId("add-blackout-period-button"),
			).not.toBeDisabled();
		});

		fireEvent.click(screen.getByTestId("add-blackout-period-button"));

		await waitFor(() => {
			expect(screen.getByRole("dialog")).toBeVisible();
		});

		const startInput = screen
			.getByTestId("blackout-start-date")
			.querySelector("input");
		const endInput = screen
			.getByTestId("blackout-end-date")
			.querySelector("input");

		if (!startInput || !endInput) {
			throw new Error("Date inputs not found");
		}

		fireEvent.change(startInput, { target: { value: "2026-04-15" } });
		fireEvent.change(endInput, { target: { value: "2026-04-10" } });

		fireEvent.click(screen.getByTestId("save-blackout-period"));

		await waitFor(() => {
			expect(
				screen.getByText("Start date must be on or before end date."),
			).toBeVisible();
		});

		expect(organisationApi.createBlackoutPeriod).not.toHaveBeenCalled();
	});

	it("does not delete a one-off period when the dialog is cancelled", async () => {
		const organisationApi = createMockOrganisationApi();
		organisationApi.getBlackoutPeriods = vi
			.fn()
			.mockResolvedValue([getMockPeriod()]);
		organisationApi.deleteBlackoutPeriod = vi.fn().mockResolvedValue(undefined);

		renderComponent(organisationApi);

		await waitFor(() => {
			expect(screen.getByText("New Year")).toBeVisible();
		});

		fireEvent.click(screen.getByTestId("delete-blackout-1"));

		await waitFor(() => {
			expect(
				screen.getByText(
					"Are you sure you want to delete this blackout period?",
				),
			).toBeVisible();
		});

		fireEvent.click(screen.getByText("Cancel"));

		await waitFor(() => {
			expect(
				screen.queryByText(
					"Are you sure you want to delete this blackout period?",
				),
			).not.toBeInTheDocument();
		});
		expect(organisationApi.deleteBlackoutPeriod).not.toHaveBeenCalled();
	});

	it("creates a recurring rule with the toggled weekdays and null open end", async () => {
		const organisationApi = createMockOrganisationApi();
		organisationApi.createRecurringBlackoutRule = vi
			.fn()
			.mockResolvedValue(undefined);

		renderComponent(organisationApi);

		await waitFor(() => {
			expect(
				screen.getByTestId("add-recurring-blackout-rule-button"),
			).not.toBeDisabled();
		});

		fireEvent.click(screen.getByTestId("add-recurring-blackout-rule-button"));

		await waitFor(() => {
			expect(screen.getByRole("dialog")).toBeVisible();
		});

		fireEvent.click(screen.getByTestId("recurring-weekday-Monday"));
		fireEvent.click(screen.getByTestId("recurring-weekday-Wednesday"));
		fireEvent.click(screen.getByTestId("recurring-weekday-Wednesday"));
		fireEvent.click(screen.getByTestId("recurring-weekday-Friday"));

		const intervalInput = screen
			.getByTestId("recurring-interval-weeks")
			.querySelector("input");
		const startInput = screen
			.getByTestId("recurring-start-date")
			.querySelector("input");
		const descInput = screen
			.getByTestId("recurring-description")
			.querySelector("input");
		if (!intervalInput || !startInput || !descInput) {
			throw new Error("Form inputs not found");
		}
		fireEvent.change(intervalInput, { target: { value: "3" } });
		fireEvent.change(startInput, { target: { value: "2026-02-02" } });
		fireEvent.change(descInput, { target: { value: "Maintenance" } });

		fireEvent.click(screen.getByTestId("save-recurring-blackout-rule"));

		await waitFor(() => {
			expect(organisationApi.createRecurringBlackoutRule).toHaveBeenCalledWith({
				weekdays: ["Monday", "Friday"],
				intervalWeeks: 3,
				start: "2026-02-02",
				end: null,
				description: "Maintenance",
			});
		});
	});

	it("validates the recurring rule end is on or after start", async () => {
		const organisationApi = createMockOrganisationApi();

		renderComponent(organisationApi);

		await waitFor(() => {
			expect(
				screen.getByTestId("add-recurring-blackout-rule-button"),
			).not.toBeDisabled();
		});

		fireEvent.click(screen.getByTestId("add-recurring-blackout-rule-button"));

		await waitFor(() => {
			expect(screen.getByRole("dialog")).toBeVisible();
		});

		fireEvent.click(screen.getByTestId("recurring-weekday-Tuesday"));

		const startInput = screen
			.getByTestId("recurring-start-date")
			.querySelector("input");
		const endInput = screen
			.getByTestId("recurring-end-date")
			.querySelector("input");
		if (!startInput || !endInput) {
			throw new Error("Date inputs not found");
		}
		fireEvent.change(startInput, { target: { value: "2026-02-10" } });
		fireEvent.change(endInput, { target: { value: "2026-02-05" } });

		fireEvent.click(screen.getByTestId("save-recurring-blackout-rule"));

		await waitFor(() => {
			expect(
				screen.getByText("Start date must be on or before end date."),
			).toBeVisible();
		});
		expect(organisationApi.createRecurringBlackoutRule).not.toHaveBeenCalled();
	});

	it("requires at least one weekday before creating a recurring rule", async () => {
		const organisationApi = createMockOrganisationApi();

		renderComponent(organisationApi);

		await waitFor(() => {
			expect(
				screen.getByTestId("add-recurring-blackout-rule-button"),
			).not.toBeDisabled();
		});

		fireEvent.click(screen.getByTestId("add-recurring-blackout-rule-button"));

		await waitFor(() => {
			expect(screen.getByRole("dialog")).toBeVisible();
		});

		const startInput = screen
			.getByTestId("recurring-start-date")
			.querySelector("input");
		if (!startInput) {
			throw new Error("Start input not found");
		}
		fireEvent.change(startInput, { target: { value: "2026-01-03" } });

		fireEvent.click(screen.getByTestId("save-recurring-blackout-rule"));

		await waitFor(() => {
			expect(
				screen.getByText("Select at least one weekday and a start date."),
			).toBeVisible();
		});

		expect(organisationApi.createRecurringBlackoutRule).not.toHaveBeenCalled();
	});

	it("renders and dismisses the load-error alert when fetching fails", async () => {
		const organisationApi = createMockOrganisationApi();
		organisationApi.getBlackoutPeriods = vi
			.fn()
			.mockRejectedValue(new Error("network down"));

		renderComponent(organisationApi);

		const alert = await screen.findByText(
			"Failed to load blackout periods or recurring rules",
		);
		expect(alert).toBeVisible();

		fireEvent.click(screen.getByLabelText("Close"));

		await waitFor(() => {
			expect(
				screen.queryByText(
					"Failed to load blackout periods or recurring rules",
				),
			).not.toBeInTheDocument();
		});
	});
});
