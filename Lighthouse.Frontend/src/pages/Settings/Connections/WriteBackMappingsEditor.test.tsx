import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type React from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ILicenseStatus } from "../../../models/ILicenseStatus";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import {
	type IWriteBackMappingDefinition,
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";
import WriteBackMappingsEditor from "./WriteBackMappingsEditor";

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: vi.fn(),
}));

const { useLicenseRestrictions } = await import(
	"../../../hooks/useLicenseRestrictions"
);

describe("WriteBackMappingsEditor", () => {
	const mockOnChange = vi.fn().mockResolvedValue(true);

	const mockPremiumLicense: ILicenseStatus = {
		hasLicense: true,
		isValid: true,
		canUsePremiumFeatures: true,
	};

	const mockFreeLicense: ILicenseStatus = {
		hasLicense: false,
		isValid: false,
		canUsePremiumFeatures: false,
	};

	const sampleAdditionalFields: IAdditionalFieldDefinition[] = [
		{ id: 1, displayName: "Forecast Date", reference: "Custom.ForecastDate" },
		{
			id: 2,
			displayName: "Work Item Age Field",
			reference: "Custom.WorkItemAge",
		},
	];

	const sampleMapping: IWriteBackMappingDefinition = {
		id: 1,
		valueSource: WriteBackValueSource.WorkItemAgeCycleTime,
		appliesTo: WriteBackAppliesTo.Team,
		additionalFieldDefinitionId: 2,
		targetValueType: WriteBackTargetValueType.Date,
		dateFormat: null,
	};

	const forecastMapping: IWriteBackMappingDefinition = {
		id: 2,
		valueSource: WriteBackValueSource.ForecastPercentile85,
		appliesTo: WriteBackAppliesTo.Portfolio,
		additionalFieldDefinitionId: 1,
		targetValueType: WriteBackTargetValueType.FormattedText,
		dateFormat: "yyyy-MM-dd",
	};

	beforeEach(() => {
		mockOnChange.mockClear();
		vi.mocked(useLicenseRestrictions).mockReturnValue({
			status: "ready",
			canCreateTeam: true,
			canUpdateTeamData: true,
			canCreatePortfolio: true,
			canUpdatePortfolioData: true,
			licenseStatus: mockPremiumLicense,
			maxTeamsWithoutPremium: 3,
			maxPortfoliosWithoutPremium: 1,
		});
	});

	describe("Rendering", () => {
		it("should show info message when no additional fields are defined", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={[]}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			expect(
				screen.getByText(
					"Define additional fields first to configure write-back.",
				),
			).toBeInTheDocument();
		});

		it("should show empty state when additional fields exist but no mappings", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			expect(screen.getByText("No write-back configured.")).toBeInTheDocument();
			expect(
				screen.getByRole("button", { name: /add write-back/i }),
			).toBeInTheDocument();
		});

		it("should render existing mappings", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[sampleMapping]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			expect(screen.getByText("Work Item Age Field")).toBeInTheDocument();
			expect(screen.getByText("Work Item Age/Cycle Time")).toBeInTheDocument();
		});
	});

	describe("Adding Mappings", () => {
		it("should open dialog when Add write-back button is clicked", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			expect(screen.getByRole("dialog")).toBeInTheDocument();
		});

		it("should add a new mapping when dialog is saved", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			// Select target field
			const targetFieldSelect = screen.getByLabelText("Target Field");
			await user.click(targetFieldSelect);
			const targetOption = await screen.findByRole("option", {
				name: "Forecast Date",
			});
			await user.click(targetOption);

			// Select value source
			const valueSourceSelect = screen.getByLabelText("Sync Value");
			await user.click(valueSourceSelect);
			const valueOption = await screen.findByRole("option", {
				name: "Work Item Age/Cycle Time",
			});
			await user.click(valueOption);

			// Save
			await user.click(screen.getByRole("button", { name: /save/i }));

			expect(mockOnChange).toHaveBeenCalledTimes(1);
			const newMappings = mockOnChange.mock.calls[0][0];
			expect(newMappings).toHaveLength(1);
			expect(newMappings[0].additionalFieldDefinitionId).toBe(1);
			expect(newMappings[0].valueSource).toBe(
				WriteBackValueSource.WorkItemAgeCycleTime,
			);
			expect(newMappings[0].id).toBeLessThan(0);
		});

		it("should close dialog when cancel is clicked", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));
			expect(screen.getByRole("dialog")).toBeInTheDocument();

			await user.click(screen.getByRole("button", { name: /cancel/i }));

			await waitFor(() => {
				expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
			});
			expect(mockOnChange).not.toHaveBeenCalled();
		});
	});

	describe("Deleting Mappings", () => {
		it("should remove a mapping when delete button is clicked", async () => {
			const user = userEvent.setup();
			const mappings = [sampleMapping, forecastMapping];

			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={mappings}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Portfolio}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			const deleteButtons = screen.getAllByLabelText("delete");
			await user.click(deleteButtons[0]);

			expect(mockOnChange).toHaveBeenCalledTimes(1);
			const remaining = mockOnChange.mock.calls[0][0];
			expect(remaining).toHaveLength(1);
			expect(remaining[0].id).toBe(forecastMapping.id);
		});
	});

	describe("Values offered to a level", () => {
		it("should hide portfolio-only sources on the Team level", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			// Open value source dropdown
			const valueSourceSelect = screen.getByLabelText("Sync Value");
			await user.click(valueSourceSelect);

			// Should see non-portfolio sources
			expect(
				screen.getByRole("option", { name: "Work Item Age/Cycle Time" }),
			).toBeInTheDocument();

			// Should NOT see portfolio-only sources
			expect(
				screen.queryByRole("option", { name: "Feature Size" }),
			).not.toBeInTheDocument();
			expect(
				screen.queryByRole("option", {
					name: "Forecasted Completion (85th Percentile)",
				}),
			).not.toBeInTheDocument();
		});

		// --- Epic #4127 slice 04: the risk is a team question ---

		it("should show all sources on the level above it", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Portfolio}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			// Open value source dropdown
			const valueSourceSelect = screen.getByLabelText("Sync Value");
			await user.click(valueSourceSelect);

			// Should see all sources
			expect(
				screen.getByRole("option", { name: "Work Item Age/Cycle Time" }),
			).toBeInTheDocument();
			expect(
				screen.getByRole("option", { name: "Feature Size" }),
			).toBeInTheDocument();
			expect(
				screen.getByRole("option", {
					name: "Forecasted Completion (85th Percentile)",
				}),
			).toBeInTheDocument();
		});

		// Both ends of a Feature, so a roadmap bar can get each of its dates from measured flow instead
		// of from somebody keeping them by hand.
		it("offers a portfolio the start of a Feature as well as its completion", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Portfolio}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			await user.click(screen.getByLabelText("Sync Value"));

			for (const percentile of [50, 70, 85, 95]) {
				expect(
					screen.getByRole("option", {
						name: `Forecasted Start (${percentile}th Percentile)`,
					}),
				).toBeInTheDocument();
			}
		});

		// A Feature sits in several portfolios and is worked by several teams, so "when does it start"
		// has no answer a single team can give - the same reason its completion percentiles are not
		// offered here either.
		it("does not offer a Feature's start to a team", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			await user.click(screen.getByLabelText("Sync Value"));

			expect(
				screen.queryByRole("option", {
					name: "Forecasted Start (85th Percentile)",
				}),
			).not.toBeInTheDocument();

			// The scope really is Team, so the absence above means the filter ran rather than the
			// dropdown never opening.
			expect(
				screen.getByRole("option", { name: "Work Item Age/Cycle Time" }),
			).toBeInTheDocument();
		});
	});

	describe("Forecast date format", () => {
		it("should show date format options for forecast sources with FormattedText type", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Portfolio}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			// Select target field
			const targetFieldSelect = screen.getByLabelText("Target Field");
			await user.click(targetFieldSelect);
			await user.click(
				await screen.findByRole("option", { name: "Forecast Date" }),
			);

			// Select a forecast source
			const valueSourceSelect = screen.getByLabelText("Sync Value");
			await user.click(valueSourceSelect);
			await user.click(
				await screen.findByRole("option", {
					name: "Forecasted Completion (85th Percentile)",
				}),
			);

			// Change to FormattedText
			const valueTypeSelect = screen.getByLabelText("Value Type");
			await user.click(valueTypeSelect);
			await user.click(await screen.findByRole("option", { name: "Text" }));

			// Date format field should appear
			expect(screen.getByLabelText("Date Format")).toBeInTheDocument();
		});

		it("should not show date format for non-forecast sources", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			// Select a non-forecast source
			const valueSourceSelect = screen.getByLabelText("Sync Value");
			await user.click(valueSourceSelect);
			await user.click(
				await screen.findByRole("option", { name: "Work Item Age/Cycle Time" }),
			);

			// Value type should not appear for non-forecast sources
			expect(screen.queryByLabelText("Value Type")).not.toBeInTheDocument();
			expect(screen.queryByLabelText("Date Format")).not.toBeInTheDocument();
		});

		it("should not show date format for forecast sources with Date type", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Portfolio}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			await user.click(screen.getByRole("button", { name: /add write-back/i }));

			// Select a forecast source
			const valueSourceSelect = screen.getByLabelText("Sync Value");
			await user.click(valueSourceSelect);
			await user.click(
				await screen.findByRole("option", {
					name: "Forecasted Completion (85th Percentile)",
				}),
			);

			// Value type should appear, but default is Date so no date format field
			expect(screen.getByLabelText("Value Type")).toBeInTheDocument();
			expect(screen.queryByLabelText("Date Format")).not.toBeInTheDocument();
		});
	});

	describe("Disabled systems", () => {
		it("should disable Add button when system type is Linear", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="Linear"
				/>,
			);

			const addButton = screen.getByRole("button", {
				name: /add write-back/i,
			});
			expect(addButton).toBeDisabled();
		});

		it("should disable Add button when system type is Csv", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="Csv"
				/>,
			);

			const addButton = screen.getByRole("button", {
				name: /add write-back/i,
			});
			expect(addButton).toBeDisabled();
		});

		it("should enable Add button for Jira", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="Jira"
				/>,
			);

			const addButton = screen.getByRole("button", {
				name: /add write-back/i,
			});
			expect(addButton).toBeEnabled();
		});
	});

	describe("License Restrictions", () => {
		it("should disable Add button when user does not have premium", () => {
			vi.mocked(useLicenseRestrictions).mockReturnValue({
				status: "ready",
				canCreateTeam: true,
				canUpdateTeamData: true,
				canCreatePortfolio: true,
				canUpdatePortfolioData: true,
				licenseStatus: mockFreeLicense,
				maxTeamsWithoutPremium: 3,
				maxPortfoliosWithoutPremium: 1,
			});

			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			const addButton = screen.getByRole("button", {
				name: /add write-back/i,
			});
			expect(addButton).toBeDisabled();
		});

		it("should allow adding mappings for premium users", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			const addButton = screen.getByRole("button", {
				name: /add write-back/i,
			});
			expect(addButton).toBeEnabled();
		});
	});

	describe("Editing Mappings", () => {
		it("should open dialog with existing mapping data when edit is clicked", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[sampleMapping]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			const editButton = screen.getByLabelText("edit");
			await user.click(editButton);

			expect(screen.getByRole("dialog")).toBeInTheDocument();
		});

		it("should update mapping when dialog is saved after editing", async () => {
			const user = userEvent.setup();
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[sampleMapping]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			const editButton = screen.getByLabelText("edit");
			await user.click(editButton);

			await user.click(screen.getByLabelText("Target Field"));
			await user.click(
				await screen.findByRole("option", { name: "Forecast Date" }),
			);

			await user.click(screen.getByRole("button", { name: /save/i }));

			expect(mockOnChange).toHaveBeenCalledTimes(1);
			const updated = mockOnChange.mock.calls[0][0];
			expect(updated).toHaveLength(1);
			expect(updated[0].additionalFieldDefinitionId).toBe(1);
		});
	});

	describe("Mapping display", () => {
		it("should show forecast date format in list for forecast FormattedText mappings", () => {
			render(
				<WriteBackMappingsEditor
					additionalFields={sampleAdditionalFields}
					mappings={[forecastMapping]}
					onChange={mockOnChange}
					appliesTo={WriteBackAppliesTo.Team}
					workTrackingSystemType="AzureDevOps"
				/>,
			);

			expect(screen.getByText("Forecast Date")).toBeInTheDocument();
			expect(
				screen.getByText("Forecasted Completion (85th Percentile)"),
			).toBeInTheDocument();
			expect(screen.getByText(/yyyy-MM-dd/)).toBeInTheDocument();
		});
	});
});

describe("WriteBackMappingsEditor inside one level's block", () => {
	beforeEach(() => {
		vi.mocked(useLicenseRestrictions).mockReturnValue({
			licenseStatus: { canUsePremiumFeatures: true },
		} as ReturnType<typeof useLicenseRestrictions>);
	});

	const openTheBlock = (appliesTo: WriteBackAppliesTo) => {
		// Spread, so the block's own settings reach the editor whatever else it asks for.
		const ofTheBlock = { appliesTo, busy: false };
		render(
			<WriteBackMappingsEditor
				additionalFields={[
					{ id: 1, displayName: "Target date", reference: "duedate" },
				]}
				mappings={[
					{
						id: 5,
						valueSource: WriteBackValueSource.WorkItemAgeCycleTime,
						appliesTo,
						additionalFieldDefinitionId: 1,
						targetValueType: WriteBackTargetValueType.Date,
						dateFormat: null,
					},
				]}
				onChange={vi.fn()}
				workTrackingSystemType="AzureDevOps"
				{...ofTheBlock}
			/>,
		);
	};

	it.each([
		{
			level: "the Team level",
			appliesTo: WriteBackAppliesTo.Team,
			offered: "SLE Risk",
			notOffered: "Feature Size",
		},
		{
			level: "the level above it",
			appliesTo: WriteBackAppliesTo.Portfolio,
			offered: "Feature Size",
			notOffered: "SLE Risk",
		},
	])(
		"offers 'Add write-back' on $level with its own values only, no 'Applies To' choice and no 'Sync with Source' heading",
		async ({ appliesTo, offered, notOffered }) => {
			const user = userEvent.setup();
			openTheBlock(appliesTo);

			expect(screen.queryByText("Sync with Source")).not.toBeInTheDocument();
			expect(screen.getByRole("listitem")).not.toHaveTextContent(
				/Team|Portfolio/,
			);
			await user.click(screen.getByRole("button", { name: "Add write-back" }));
			expect(screen.queryByLabelText("Applies To")).not.toBeInTheDocument();
			await user.click(screen.getByLabelText("Sync Value"));

			expect(screen.getByRole("option", { name: offered })).toBeInTheDocument();
			expect(
				screen.queryByRole("option", { name: notOffered }),
			).not.toBeInTheDocument();
		},
	);
});

describe("WriteBackMappingsEditor, what it shows and holds back", () => {
	const fields = [{ id: 1, displayName: "Target date", reference: "duedate" }];
	const age: IWriteBackMappingDefinition = {
		id: 5,
		valueSource: WriteBackValueSource.WorkItemAgeCycleTime,
		appliesTo: WriteBackAppliesTo.Portfolio,
		additionalFieldDefinitionId: 1,
		targetValueType: WriteBackTargetValueType.Date,
		dateFormat: null,
	};
	const forecast: IWriteBackMappingDefinition = {
		...age,
		id: 6,
		valueSource: WriteBackValueSource.ForecastPercentile85,
	};
	const EMPTY = "No write-back configured.";
	const REFUSAL = "Refused by the server.";

	beforeEach(() => {
		vi.mocked(useLicenseRestrictions).mockReturnValue({
			licenseStatus: { canUsePremiumFeatures: true },
		} as ReturnType<typeof useLicenseRestrictions>);
	});

	const editor = (
		props: Partial<React.ComponentProps<typeof WriteBackMappingsEditor>> = {},
	) => (
		<WriteBackMappingsEditor
			additionalFields={fields}
			mappings={[age]}
			appliesTo={WriteBackAppliesTo.Portfolio}
			workTrackingSystemType="AzureDevOps"
			onChange={vi.fn().mockResolvedValue(true)}
			{...props}
		/>
	);

	const addButtonOfTheBlock = () =>
		screen.getByRole("button", { name: "Add write-back" });

	it("shows the format only for a forecast written as text", () => {
		render(
			editor({
				mappings: [
					{
						...forecast,
						targetValueType: WriteBackTargetValueType.FormattedText,
						dateFormat: "yyyy-MM-dd",
					},
					{ ...forecast, id: 7, dateFormat: "dd.MM.yyyy" },
					{
						...age,
						targetValueType: WriteBackTargetValueType.FormattedText,
						dateFormat: "MM/dd/yyyy",
					},
				],
			}),
		);

		expect(
			screen.getAllByRole("listitem").map((row) => row.textContent),
		).toEqual([
			"Target dateForecasted Completion (85th Percentile) · Format: yyyy-MM-dd",
			"Target dateForecasted Completion (85th Percentile)",
			"Target dateWork Item Age/Cycle Time",
		]);
		expect(screen.queryByText(EMPTY)).not.toBeInTheDocument();
		expect(screen.queryByRole("alert")).not.toBeInTheDocument();
	});

	it("shows neither a list nor the empty text without any field", () => {
		const { rerender } = render(editor({ additionalFields: [] }));
		expect(screen.queryByRole("list")).not.toBeInTheDocument();

		rerender(editor({ additionalFields: [], mappings: [] }));
		expect(screen.queryByText(EMPTY)).not.toBeInTheDocument();

		rerender(editor({ mappings: [] }));
		expect(screen.getByText(EMPTY)).toBeInTheDocument();
		expect(screen.queryByRole("list")).not.toBeInTheDocument();
	});

	it("names a mapping whose field is gone by the field's number", () => {
		render(editor({ mappings: [{ ...age, additionalFieldDefinitionId: 99 }] }));

		expect(screen.getByRole("listitem")).toHaveTextContent(
			"99Work Item Age/Cycle Time",
		);
	});

	it("shows a refusal above the list, and only inside the dialog while that is open", () => {
		render(editor({ refusal: REFUSAL }));
		expect(screen.getByRole("alert")).toHaveTextContent(REFUSAL);

		fireEvent.click(screen.getByRole("button", { name: "edit" }));

		expect(screen.getAllByText(REFUSAL)).toHaveLength(1);
		expect(
			within(screen.getByRole("dialog")).getByText(REFUSAL),
		).toBeInTheDocument();
	});

	it("shows the stored values again after a change was cancelled", async () => {
		render(
			editor({
				additionalFields: [
					...fields,
					{ id: 2, displayName: "Due", reference: "due" },
				],
			}),
		);
		const targetField = () =>
			screen.getByRole("combobox", { name: "Target Field" });

		fireEvent.click(screen.getByRole("button", { name: "edit" }));
		fireEvent.mouseDown(targetField());
		fireEvent.click(screen.getByRole("option", { name: "Due" }));
		fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		fireEvent.click(screen.getByRole("button", { name: "edit" }));

		expect(targetField()).toHaveTextContent("Target date");
	});

	it("tells two new mappings apart, both as not yet stored", async () => {
		const onChange = vi.fn().mockResolvedValue(true);
		render(editor({ mappings: [], onChange }));

		const addOne = async () => {
			fireEvent.click(addButtonOfTheBlock());
			fireEvent.mouseDown(
				screen.getByRole("combobox", { name: "Target Field" }),
			);
			fireEvent.click(screen.getByRole("option", { name: "Target date" }));
			fireEvent.click(screen.getByRole("button", { name: "Save" }));
			await waitFor(() =>
				expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
			);
		};
		await addOne();
		await addOne();

		const [first, second] = onChange.mock.calls.map((call) => call[0][0].id);
		expect(first).toBeLessThan(0);
		expect(second).toBeLessThan(0);
		expect(second).not.toBe(first);
	});

	it("holds add, edit and delete while a save is running", () => {
		render(editor({ busy: true }));

		expect(addButtonOfTheBlock()).toBeDisabled();
		expect(screen.getByRole("button", { name: "edit" })).toBeDisabled();
		expect(screen.getByRole("button", { name: "delete" })).toBeDisabled();
	});

	it.each(["Linear", "Csv", "ServiceNow", null] as const)(
		"offers no usable add or delete for %s",
		(tracker) => {
			render(editor({ workTrackingSystemType: tracker }));

			expect(addButtonOfTheBlock()).toBeDisabled();
			expect(screen.getByRole("button", { name: "delete" })).toBeDisabled();
		},
	);

	it("holds add and edit until the licence is known", () => {
		vi.mocked(useLicenseRestrictions).mockReturnValue({
			licenseStatus: null,
		} as ReturnType<typeof useLicenseRestrictions>);

		render(editor());

		expect(addButtonOfTheBlock()).toBeDisabled();
		expect(screen.getByRole("button", { name: "edit" })).toBeDisabled();
	});
});
