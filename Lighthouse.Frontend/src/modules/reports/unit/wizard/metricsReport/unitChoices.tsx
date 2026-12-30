import {
	Button,
	CircularProgress,
	MenuItem,
	Stack,
	TextField,
	Typography,
} from "@mui/material";
import type React from "react";
import {
	LICENSE_UNREADABLE_MESSAGE,
	useLicenseRestrictions,
} from "../../../../../hooks/useLicenseRestrictions";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import { useAskAgain, useChartUnit } from "../../../../flow-metrics";
import type { IReportOwner } from "../../../models/Report";
import { measures } from "../../metricsReport/reportChartSettings";
import { measureWords, sizeAxisWords } from "../../metricsReport/sectionName";
import type { SettingChoice } from "./settingChoice";
import Ticked from "./Ticked";

/* The choices that depend on what the unit has set up. */

const DEFAULT_CYCLE_TIME = 0;

type ReadUnit = NonNullable<ReturnType<typeof useChartUnit>["unit"]>;

/** Draws a choice once the unit is there, and until then says that it is on its way or could not be loaded. */
const OnceTheUnitIsRead: React.FC<{
	readonly unit: IReportOwner;
	readonly children: (read: ReadUnit) => React.ReactNode;
}> = ({ unit: { level, id }, children }) => {
	const { unit, status } = useChartUnit({ level, number: id });
	const askAgain = useAskAgain({ level, number: id });

	if (status === "error") {
		return (
			<Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
				<Typography color="text.secondary">Could not load.</Typography>
				<Button onClick={askAgain}>Retry</Button>
			</Stack>
		);
	}
	if (unit === null) {
		return <CircularProgress size={20} aria-label="Loading" />;
	}
	return children(unit);
};

/** What stands in the list for a stored Cycle Time the unit does not offer. */
const whyNotOffered = (isPremium: boolean | undefined) => {
	if (isPremium === undefined) return "Could not load the license";
	return isPremium ? "No longer exists" : "Needs a Premium licence";
};

export const NamedCycleTimeChoice: SettingChoice = ({
	unit,
	settings,
	set,
	disabled,
	getTerm,
}) => {
	const license = useLicenseRestrictions();
	const stored = settings.namedCycleTime ?? DEFAULT_CYCLE_TIME;
	if (unit === undefined) return null;

	return (
		<OnceTheUnitIsRead unit={unit}>
			{({ cycleTimeDefinitions: definitions = [] }) => {
				const isMissing =
					stored !== DEFAULT_CYCLE_TIME &&
					!definitions.some(({ id }) => id === stored);
				if (definitions.length === 0 && !isMissing) return null;
				// Until the license is read no Cycle Time is offered, so none can be called missing.
				if (
					isMissing &&
					license.licenseStatus === null &&
					license.status === "loading"
				) {
					return <CircularProgress size={20} aria-label="Loading" />;
				}
				return (
					<TextField
						select
						label={getTerm(TERMINOLOGY_KEYS.CYCLE_TIME)}
						value={stored}
						disabled={disabled}
						onChange={(event) => {
							const chosen = Number(event.target.value);
							set({
								namedCycleTime: chosen === DEFAULT_CYCLE_TIME ? null : chosen,
							});
						}}
					>
						<MenuItem value={DEFAULT_CYCLE_TIME}>Default</MenuItem>
						{isMissing && (
							<MenuItem value={stored} disabled>
								{whyNotOffered(license.licenseStatus?.canUsePremiumFeatures)}
							</MenuItem>
						)}
						{definitions.map(({ id, name }) => (
							<MenuItem key={id} value={id}>
								{name}
							</MenuItem>
						))}
					</TextField>
				);
			}}
		</OnceTheUnitIsRead>
	);
};

export const SizeAgainstChoice: SettingChoice = ({
	unit,
	settings,
	set,
	disabled,
	getTerm,
}) => {
	if (unit === undefined) return null;

	return (
		<OnceTheUnitIsRead unit={unit}>
			{(read) => {
				// The lowest level has nothing below its items, so it has no estimates to draw against.
				const hasEstimates = unit.level > 1 && read.hasEstimates === true;
				return (
					<TextField
						select
						label="Size against"
						value={
							settings.sizeAgainst ?? (hasEstimates ? "estimate" : "cycle-time")
						}
						disabled={disabled}
						onChange={(event) => set({ sizeAgainst: event.target.value })}
					>
						{["estimate", "cycle-time", "closed-date"]
							.filter(
								(axis) =>
									axis !== "estimate" ||
									hasEstimates ||
									settings.sizeAgainst === "estimate",
							)
							.map((axis) => (
								<MenuItem key={axis} value={axis}>
									{sizeAxisWords(axis, getTerm)}
								</MenuItem>
							))}
					</TextField>
				);
			}}
		</OnceTheUnitIsRead>
	);
};

export const FilteredChoice: SettingChoice = ({
	unit,
	settings,
	set,
	disabled,
	getTerm,
}) => {
	const license = useLicenseRestrictions();
	if (unit === undefined) return null;
	const isStored = settings.filtered === true;

	return (
		<OnceTheUnitIsRead unit={unit}>
			{({ hasThroughputFilter }) => {
				const { licenseStatus } = license;
				if (licenseStatus === null && license.status === "loading") {
					return <CircularProgress size={20} aria-label="Loading" />;
				}
				// A filtered section keeps its box, so that it can be switched off.
				const isOffered =
					isStored ||
					(licenseStatus?.canUsePremiumFeatures && hasThroughputFilter);
				if (!isOffered) {
					return licenseStatus === null ? (
						<Typography color="text.secondary">
							{LICENSE_UNREADABLE_MESSAGE}
						</Typography>
					) : null;
				}
				return (
					<Ticked
						label={`Filtered ${getTerm(TERMINOLOGY_KEYS.THROUGHPUT)}`}
						checked={isStored}
						disabled={disabled}
						onChange={(filtered) => set({ filtered })}
					/>
				);
			}}
		</OnceTheUnitIsRead>
	);
};

export const MeasureChoice: SettingChoice = ({
	unit,
	settings,
	set,
	disabled,
	getTerm,
	sizedItems,
}) => (
	<TextField
		select
		label="Measure"
		value={settings.metric ?? "throughput"}
		disabled={disabled}
		onChange={(event) => set({ metric: event.target.value })}
	>
		{Object.keys(measures)
			.filter((measure) => measure !== "feature-size" || (unit?.level ?? 1) > 1)
			.map((measure) => (
				<MenuItem key={measure} value={measure}>
					{measureWords(measure, { getTerm, sizedItems })}
				</MenuItem>
			))}
	</TextField>
);
