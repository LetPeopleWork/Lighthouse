import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	type IWriteBackMappingDefinition,
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";
import MappingEditDialog from "./MappingEditDialog";

const COMPLETION_85 = "Forecasted Completion (85th Percentile)";
const COMPLETION_70 = "Forecasted Completion (70th Percentile)";
const FEATURE_SIZE = "Feature Size";
const AGE = "Work Item Age/Cycle Time";

const forecastsAsText: IWriteBackMappingDefinition = {
	id: 5,
	valueSource: WriteBackValueSource.ForecastPercentile85,
	appliesTo: WriteBackAppliesTo.Portfolio,
	additionalFieldDefinitionId: 1,
	targetValueType: WriteBackTargetValueType.FormattedText,
	dateFormat: "dd.MM.yyyy",
};

const openTheDialog = ({
	mapping = forecastsAsText,
	appliesTo = WriteBackAppliesTo.Portfolio,
	busy = false,
	refusal = undefined as string | undefined,
} = {}) => {
	const onSave = vi.fn();
	render(
		<MappingEditDialog
			open
			mapping={mapping}
			appliesTo={appliesTo}
			additionalFields={[
				{ id: 1, displayName: "Target date", reference: "duedate" },
			]}
			busy={busy}
			refusal={refusal}
			onSave={onSave}
			onCancel={vi.fn()}
		/>,
	);
	return { onSave };
};

const select = (name: string) => screen.getByRole("combobox", { name });
const openChoices = (name: string) => fireEvent.mouseDown(select(name));
const pick = (name: string, option: string) => {
	openChoices(name);
	fireEvent.click(screen.getByRole("option", { name: option }));
};
const format = () => screen.getByRole("combobox", { name: "Date Format" });
const typeFormat = (value: string) =>
	fireEvent.change(format(), { target: { value } });
const saveButton = () => screen.getByRole("button", { name: "Save" });

describe("MappingEditDialog", () => {
	it("shows the stored field, value, type and date format of the mapping being edited", () => {
		openTheDialog();

		expect(screen.getByRole("heading")).toHaveTextContent("Edit write-back");
		expect(select("Target Field")).toHaveTextContent("Target date");
		expect(select("Sync Value")).toHaveTextContent(COMPLETION_85);
		expect(select("Value Type")).toHaveTextContent("Text");
		expect(format()).toHaveValue("dd.MM.yyyy");
		expect(screen.queryByRole("alert")).not.toBeInTheDocument();
	});

	it("keeps the type and the format from one forecast value to another, and drops both for a value that is no forecast", () => {
		const { onSave } = openTheDialog();

		pick("Sync Value", COMPLETION_70);
		expect(format()).toHaveValue("dd.MM.yyyy");

		pick("Sync Value", FEATURE_SIZE);
		expect(screen.queryByLabelText("Value Type")).not.toBeInTheDocument();
		expect(screen.queryByLabelText("Date Format")).not.toBeInTheDocument();
		fireEvent.click(saveButton());
		expect(onSave).toHaveBeenCalledWith({
			...forecastsAsText,
			valueSource: WriteBackValueSource.FeatureSize,
			targetValueType: WriteBackTargetValueType.Date,
			dateFormat: null,
		});

		pick("Sync Value", COMPLETION_85);
		expect(select("Value Type")).toHaveTextContent("Date");
		pick("Value Type", "Text");
		expect(format()).toHaveValue("");
	});

	it("forgets the date format when the type goes back to Date", () => {
		openTheDialog();

		pick("Value Type", "Date");
		expect(screen.queryByLabelText("Date Format")).not.toBeInTheDocument();
		pick("Value Type", "Text");

		expect(format()).toHaveValue("");
	});

	it("starts with an empty format for a mapping that was stored without one", () => {
		openTheDialog({
			mapping: {
				...forecastsAsText,
				targetValueType: WriteBackTargetValueType.Date,
				dateFormat: null,
			},
		});

		pick("Value Type", "Text");

		expect(format()).toHaveValue("");
	});

	it("offers the preset formats, holds Save for formatted text without a format and sends a typed one trimmed", () => {
		const { onSave } = openTheDialog();

		typeFormat("");
		fireEvent.keyDown(format(), { key: "ArrowDown" });
		expect(
			within(screen.getByRole("listbox"))
				.getAllByRole("option")
				.map((option) => option.textContent),
		).toEqual(["yyyy-MM-dd", "MM/dd/yyyy", "dd.MM.yyyy", "dd MMM yyyy"]);

		expect(saveButton()).toBeDisabled();
		typeFormat("   ");
		expect(saveButton()).toBeDisabled();
		typeFormat("  yy/MM  ");
		fireEvent.click(saveButton());

		expect(onSave).toHaveBeenCalledWith({
			...forecastsAsText,
			dateFormat: "yy/MM",
		});
	});

	it("holds Save until a field is picked", () => {
		openTheDialog({
			mapping: {
				...forecastsAsText,
				id: -1,
				additionalFieldDefinitionId: null,
			},
		});

		expect(saveButton()).toBeDisabled();
		pick("Target Field", "Target date");
		expect(saveButton()).toBeEnabled();
	});

	it("holds Save while a save is running and shows why the last one was refused", () => {
		openTheDialog({ busy: true, refusal: "Refused by the server." });

		expect(saveButton()).toBeDisabled();
		expect(screen.getByRole("alert")).toHaveTextContent(
			"Refused by the server.",
		);
	});

	it.each([
		{
			level: "the Team level",
			appliesTo: WriteBackAppliesTo.Team,
			offered: [AGE, "SLE Risk"],
		},
		{
			level: "the level above it",
			appliesTo: WriteBackAppliesTo.Portfolio,
			offered: [
				AGE,
				FEATURE_SIZE,
				"Forecasted Completion (50th Percentile)",
				COMPLETION_70,
				COMPLETION_85,
				"Forecasted Completion (95th Percentile)",
				"Forecasted Start (50th Percentile)",
				"Forecasted Start (70th Percentile)",
				"Forecasted Start (85th Percentile)",
				"Forecasted Start (95th Percentile)",
			],
		},
	])("offers exactly the values of $level", ({ appliesTo, offered }) => {
		openTheDialog({ appliesTo });

		openChoices("Sync Value");

		expect(
			screen.getAllByRole("option").map((option) => option.textContent),
		).toEqual(offered);
	});
});
