import {
	Alert,
	Autocomplete,
	Box,
	CircularProgress,
	FormControlLabel,
	Switch,
	TextField,
	Typography,
} from "@mui/material";
import type React from "react";
import { useContext, useRef, useState } from "react";
import { FeatureGrid } from "../../../../../components/Common/FeatureGrid";
import type {
	DeliverySourcePreviewEmptyReason,
	IDeliverySourceOption,
	IDeliverySourcePreview,
	SourceOptionBlockReason,
} from "../../../../../models/Delivery/DeliverySource";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../../../services/TerminologyContext";
import type { WidgetStatus } from "../../../../Common/MetricsView/widgetStatus";
import { RetryByReopeningNotice } from "./RetryByReopeningNotice";
import type { DeliverySourceOptionsState } from "./useDeliverySourceOptions";

/**
 * The entry a delivery already follows, as the delivery itself remembers it. It is remembered
 * separately from the offered list because the two disagree on purpose: the list hides entries that
 * have shipped or been archived, while a binding to one of those keeps working.
 */
export interface DeliverySourceCurrentSelection {
	id: string;
	name: string;
	date: Date | null;
}

export interface DeliverySourceTabProps {
	upperUnitId: number;
	sourceKey: string;
	sourceName: string;
	featuresTerm: string;
	/** The word of the unit, or none while the word of its level is not read. */
	portfolioTerm: string | undefined;
	/** What this delivery follows today, or null when it follows nothing yet. */
	currentSelection: DeliverySourceCurrentSelection | null;
	/** Told which entry is on screen, so the form can show the name and date it would take. */
	onOptionPicked: (option: IDeliverySourceOption) => void;
	/** Whether the Lighthouse forecast is written back onto the entry this Delivery follows. */
	publishForecast: boolean;
	onPublishForecastChange: (publish: boolean) => void;
	/** Where the list of entries the tracker offers stands, asked for by whoever hosts the tab. */
	optionList: DeliverySourceOptionsState;
}

/**
 * The tracker a source lives in, named as the tracker names itself, so the reader is sent to the
 * right place to fix a missing date. A source not listed here falls back to the tenant's own word.
 */
const trackerWordBySourceKey: Record<string, string> = {
	"jira-release": "Jira",
};

const blockedReason: Record<
	SourceOptionBlockReason,
	(trackerWord: string) => string
> = {
	NoDateSet: (trackerWord) =>
		`No date in ${trackerWord}: set one there to follow it`,
	RetiredAtSource: () => "No longer available",
};

const emptyPreviewExplanation = (
	reason: DeliverySourcePreviewEmptyReason,
	sourceName: string,
	featuresTerm: string,
	portfolioTerm: string | undefined,
): string => {
	if (reason === "NothingTaggedAgainstTheSource") {
		return `Nothing is tagged against this ${sourceName} yet. Tag the ${featuresTerm} you expect to ship with it and they will show up here.`;
	}

	if (reason === "TaggedWorkNotTrackedByThisPortfolio") {
		const [trackedBy, widen] =
			portfolioTerm === undefined
				? ["here", "what is covered here"]
				: [`by this ${portfolioTerm}`, `what the ${portfolioTerm} covers`];
		return `Work is tagged against this ${sourceName}, but none of those ${featuresTerm} are tracked ${trackedBy}. Widen ${widen} to bring them in.`;
	}

	return `This ${sourceName} has no ${featuresTerm} to show.`;
};

/**
 * Two projects on one connection routinely name a Release the same thing, so the project it came
 * from travels with every entry. It is what tells two same-named entries apart on screen, and it is
 * searchable too, so a reader who remembers only the project can type that instead.
 */
const projectSuffix = (option: IDeliverySourceOption): string =>
	`(${option.projectName})`;

/**
 * An entry offered by nobody: the one this delivery already follows, which the server's list can
 * legitimately no longer hold once its Release has shipped or been archived. Offering it anyway is
 * what keeps a form opened on such a delivery from showing an empty box and letting the next save
 * quietly drop the binding. The project is left blank because the delivery never recorded one.
 */
const asOfferedEntry = (
	current: DeliverySourceCurrentSelection,
): IDeliverySourceOption => ({
	id: current.id,
	name: current.name,
	date: current.date,
	projectKey: "",
	projectName: "",
	isSelectable: true,
	blockedBecause: null,
});

const withCurrentSelection = (
	offered: IDeliverySourceOption[],
	current: DeliverySourceCurrentSelection | null,
): IDeliverySourceOption[] => {
	if (current === null) {
		return offered;
	}

	if (offered.some((option) => option.id === current.id)) {
		return offered;
	}

	return [asOfferedEntry(current), ...offered];
};

const sourceOptionLabel = (option: IDeliverySourceOption): string =>
	option.projectName === ""
		? option.name
		: `${option.name} ${projectSuffix(option)}`;

/**
 * Read in UTC, because that is the day the work tracking system holds. Read as this browser's day it
 * would name the day before west of UTC, and disagree with the date field filled in beside it.
 */
const trackerDay = (date: Date): string =>
	date.toLocaleDateString(undefined, { timeZone: "UTC" });

const SourceOptionRow: React.FC<{
	liProps: React.HTMLAttributes<HTMLLIElement>;
	option: IDeliverySourceOption;
	trackerWord: string;
}> = ({ liProps, option, trackerWord }) => {
	// Whether an entry can be picked is the server's verdict, carried on the entry itself. Working it
	// out again from the date here would give two answers that drift apart, and the drift only shows
	// up when somebody binds a Release the picker told them they could not. Taking the click handler
	// away is what makes the refusal real: greying the row out is only a stylesheet away.
	const rowProps = option.isSelectable
		? liProps
		: { ...liProps, onClick: undefined };

	return (
		<li {...rowProps}>
			<span>{option.name}</span>{" "}
			{option.projectName === "" ? null : (
				<Typography component="span" variant="caption" color="text.secondary">
					{projectSuffix(option)}
				</Typography>
			)}
			{option.blockedBecause === null ? null : (
				<Typography
					component="span"
					variant="caption"
					color="text.secondary"
					sx={{ ml: 1 }}
				>
					{blockedReason[option.blockedBecause](trackerWord)}
				</Typography>
			)}
		</li>
	);
};

const SourceOptionPicker: React.FC<{
	sourceName: string;
	trackerWord: string;
	options: IDeliverySourceOption[];
	selectedId: string;
	onSelect: (option: IDeliverySourceOption) => void;
}> = ({ sourceName, trackerWord, options, selectedId, onSelect }) => (
	<Autocomplete
		fullWidth
		options={options}
		value={options.find((option) => option.id === selectedId) ?? null}
		onChange={(_event, picked) => {
			if (picked !== null) {
				onSelect(picked);
			}
		}}
		getOptionLabel={sourceOptionLabel}
		getOptionKey={(option) => option.id}
		getOptionDisabled={(option) => !option.isSelectable}
		isOptionEqualToValue={(option, picked) => option.id === picked.id}
		renderOption={(props, option) => {
			const { key, ...liProps } = props;
			return (
				<SourceOptionRow
					key={key}
					liProps={liProps}
					option={option}
					trackerWord={trackerWord}
				/>
			);
		}}
		renderInput={(params) => (
			<TextField
				{...params}
				label={sourceName}
				placeholder={`Type to search ${sourceName}s`}
			/>
		)}
	/>
);

const SourcePreview: React.FC<{
	preview: IDeliverySourcePreview;
	sourceName: string;
	featuresTerm: string;
	portfolioTerm: string | undefined;
	upperUnitId: number;
}> = ({ preview, sourceName, featuresTerm, portfolioTerm, upperUnitId }) => (
	<Box sx={{ mt: 3 }} data-testid="delivery-source-preview">
		<Typography variant="subtitle2" sx={{ mb: 1 }}>
			{preview.name} would set the date to {trackerDay(preview.date)}
		</Typography>
		{preview.features.length === 0 ? (
			<Alert severity="info" data-testid="delivery-source-preview-empty">
				{emptyPreviewExplanation(
					preview.emptyBecause,
					sourceName,
					featuresTerm,
					portfolioTerm,
				)}
			</Alert>
		) : (
			<Box sx={{ height: 200 }}>
				<FeatureGrid
					features={preview.features}
					selectedFeatureIds={preview.features.map((feature) => feature.id)}
					storageKey={`delivery-source-preview-${upperUnitId}`}
					mode="readonly"
				/>
			</Box>
		)}
	</Box>
);

/**
 * Off unless somebody asks for it, and asked for per Delivery rather than once for the whole
 * connection. Whether Lighthouse may write to this tracker at all is a credential question that
 * belongs to whoever owns the connection; whether a particular forecast should be broadcast is an
 * editorial one, and a Portfolio routinely holds entries shared with a customer beside entries
 * nobody outside the team should read.
 *
 * Disabled until an entry is picked, because there is nowhere for the forecast to go until then.
 */
const PublishForecastSwitch: React.FC<{
	sourceName: string;
	hasPickedAnEntry: boolean;
	publishForecast: boolean;
	onChange: (publish: boolean) => void;
}> = ({ sourceName, hasPickedAnEntry, publishForecast, onChange }) => (
	<Box sx={{ mt: 2 }}>
		<FormControlLabel
			control={
				<Switch
					checked={publishForecast}
					disabled={!hasPickedAnEntry}
					onChange={(event) => onChange(event.target.checked)}
					slotProps={{
						input: { "aria-label": `Publish forecast to the ${sourceName}` },
					}}
				/>
			}
			label={`Publish forecast to the ${sourceName}`}
		/>
		<Typography variant="caption" color="text.secondary" component="p">
			{`Lighthouse writes its own block into the ${sourceName} description and keeps it up to date, so people who never open Lighthouse can see the forecast. Nothing else in the description is touched.`}
		</Typography>
	</Box>
);

/** The tab's body, naming whether its list is on screen yet so a reader waiting on it can tell. */
const SourceTabBody: React.FC<{
	status: WidgetStatus;
	children: React.ReactNode;
}> = ({ status, children }) => (
	<Box data-testid="delivery-source-tab-body" data-widget-status={status}>
		{children}
	</Box>
);

/** What the tab shows while it cannot show the list yet, whatever it is still waiting for. */
export const DeliverySourceTabLoading: React.FC<{ sourceName: string }> = ({
	sourceName,
}) => (
	<SourceTabBody status="loading">
		<Box
			sx={{
				display: "flex",
				flexDirection: "column",
				alignItems: "center",
				gap: 1,
				py: 4,
			}}
		>
			<CircularProgress />
			<Typography variant="body2" color="text.secondary">
				{`Getting the ${sourceName}s…`}
			</Typography>
		</Box>
	</SourceTabBody>
);

/**
 * Shows which entry of the work tracking system this Delivery takes its date from, and what that
 * means for it: the date it would land on and the work that would come along with it.
 */
export const DeliverySourceTab: React.FC<DeliverySourceTabProps> = ({
	upperUnitId,
	sourceKey,
	sourceName,
	featuresTerm,
	portfolioTerm,
	currentSelection,
	onOptionPicked,
	publishForecast,
	onPublishForecastChange,
	optionList,
}) => {
	const { deliveryService } = useContext(ApiServiceContext);
	const { getTerm } = useTerminology();
	const trackerWord =
		trackerWordBySourceKey[sourceKey] ??
		getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);
	const [selectedId, setSelectedId] = useState(currentSelection?.id ?? "");
	const [preview, setPreview] = useState<IDeliverySourcePreview | null>(null);
	const [previewFailed, setPreviewFailed] = useState(false);
	const awaitedOptionId = useRef("");

	/**
	 * A preview costs a round trip whose length depends on how much work carries the entry, so two
	 * picks in a row routinely come back in the other order. Anything but the answer to the pick
	 * that is still on screen is dropped, because the panel and the picker naming different entries
	 * is a confidently wrong answer to the only question this tab exists to ask.
	 */
	const handleSelect = (option: IDeliverySourceOption) => {
		setSelectedId(option.id);
		setPreview(null);
		setPreviewFailed(false);
		awaitedOptionId.current = option.id;
		onOptionPicked(option);

		deliveryService
			.previewDeliverySource(upperUnitId, sourceKey, option.id)
			.then((fetched) => {
				if (awaitedOptionId.current === option.id) {
					setPreview(fetched);
				}
			})
			.catch(() => {
				if (awaitedOptionId.current === option.id) {
					setPreviewFailed(true);
				}
			});
	};

	if (optionList.status === "error") {
		return (
			<SourceTabBody status="error">
				<RetryByReopeningNotice
					severity="error"
					problem={`The list of ${sourceName} entries could not be loaded.`}
				/>
			</SourceTabBody>
		);
	}

	if (optionList.status === "loading" || optionList.options === undefined) {
		return <DeliverySourceTabLoading sourceName={sourceName} />;
	}

	// Merged on the way out rather than into the answer, so what the server said stays what the
	// server said and a form opened on a different Delivery gets its own entry offered.
	const options = withCurrentSelection(optionList.options, currentSelection);

	const previewOnItsWay =
		awaitedOptionId.current !== "" && preview === null && !previewFailed;

	return (
		<SourceTabBody status="ready">
			<Typography variant="h6" sx={{ mb: 2 }}>
				Preview a {sourceName}
			</Typography>
			<SourceOptionPicker
				sourceName={sourceName}
				trackerWord={trackerWord}
				options={options}
				selectedId={selectedId}
				onSelect={handleSelect}
			/>
			<PublishForecastSwitch
				sourceName={sourceName}
				hasPickedAnEntry={selectedId !== ""}
				publishForecast={publishForecast}
				onChange={onPublishForecastChange}
			/>
			{previewOnItsWay && (
				<Box sx={{ display: "flex", justifyContent: "center", mt: 2 }}>
					<CircularProgress size={20} />
				</Box>
			)}
			{previewFailed && (
				<Alert severity="error" sx={{ mt: 2 }}>
					This {sourceName} could not be previewed. Try again in a moment.
				</Alert>
			)}
			{preview === null ? null : (
				<SourcePreview
					preview={preview}
					sourceName={sourceName}
					featuresTerm={featuresTerm}
					portfolioTerm={portfolioTerm}
					upperUnitId={upperUnitId}
				/>
			)}
		</SourceTabBody>
	);
};
