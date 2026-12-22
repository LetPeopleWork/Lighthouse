import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import FormHelperText from "@mui/material/FormHelperText";
import Typography from "@mui/material/Typography";
import { useContext, useState } from "react";
import EstimationDefaultEditor from "../../../components/Common/Connection/EstimationDefaultEditor";
import UpdateQuestion, {
	type WhatChanges,
	type WhyUpdate,
} from "../../../components/Common/Connection/UpdateQuestion";
import {
	directionTip,
	directionTipTermsFrom,
	parentSourcesTip,
} from "../../../components/Common/ConnectionDefault/fieldDirectionTips";
import ParentSourcesList from "../../../components/Common/ConnectionDefault/ParentSourcesList";
import FormSelectField, {
	type FieldInfo,
} from "../../../components/Common/FormSelectField/FormSelectField";
import InfoPopoverButton from "../../../components/Common/InfoPopoverButton/InfoPopoverButton";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import type { ParentSourceEntry } from "../../../models/Common/ParentSourceEntry";
import type { LevelWords } from "../../../models/Levels/LevelWords";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type {
	IEstimationDefault,
	WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";
import LevelSectionLabel from "./LevelSectionLabel";
import {
	type ILevelDefaultRow,
	type ILevelDefaultsEdit,
	type LevelDefaultSetting,
	rowsOfLevel,
	savedSeveralParentSources,
} from "./levelDefaultsEdit";

export const CHANGED_MEANWHILE =
	"Someone changed this meanwhile. Reload to see the current value.";

const THE_OWN_PARENT_ALONE: ParentSourceEntry[] = [{ kind: "TrackerParent" }];

/** What the followers of each setting read differently once updated; an estimation is read when a page loads. */
const WHAT_CHANGES: Partial<Record<LevelDefaultSetting, WhatChanges>> = {
	parentSources: "parents",
	dependencyField: "dependencies",
	sizeEstimateField: "sizes",
	featureOwnerField: "owners",
};

interface LevelDefaultsBlockProps {
	connectionId: number;
	level: IMappedLevel;
	/** The version the level's defaults were read at; absent while nothing is stored for the level yet. */
	version?: string;
	fields: IAdditionalFieldDefinition[];
	words: LevelWords;
	/** The tracker the connection talks to, which names its own parent in the parent sources editor. */
	tracker?: WorkTrackingSystemType;
	/** Called once a save is stored, so the tab reads the level again. */
	onSaved?: () => void;
}

interface Editing {
	member: LevelDefaultSetting;
	sent: ILevelDefaultsEdit;
	/** The version the edit started from, so a save over someone else's later change is refused. */
	version?: string;
}

const whyUpdateFor = (
	member: LevelDefaultSetting,
	setting: string,
	units: string,
	items: string,
): WhyUpdate => {
	const change = WHAT_CHANGES[member];
	return change === undefined
		? { because: "estimation", units }
		: {
				because: "defaults",
				units,
				items,
				setting: `${units} level's ${setting}`,
				change,
			};
};

// The wire leaves a part of the bundle out where the editor expects it spelled out.
const asEstimationDefault = (
	bundle: ILevelDefaultsEdit["estimation"],
): IEstimationDefault | null =>
	bundle
		? {
				additionalFieldDefinitionId: bundle.additionalFieldDefinitionId ?? null,
				unit: bundle.unit ?? null,
				useNonNumericEstimation: bundle.useNonNumericEstimation ?? false,
				estimationCategoryValues: bundle.estimationCategoryValues ?? [],
			}
		: null;

const refusalOf = (error: unknown): string => {
	if (error instanceof ApiError && error.code === 409) {
		return CHANGED_MEANWHILE;
	}
	return error instanceof Error ? error.message : String(error);
};

/** One level's shared defaults on Connection mapping: a row per setting the level holds, each edited and saved on its own. */
export function LevelDefaultsBlock({
	connectionId,
	level,
	version,
	fields,
	words,
	tracker = "Jira",
	onSaved,
}: Readonly<LevelDefaultsBlockProps>) {
	const { connectionMappingService } = useContext(ApiServiceContext);
	const reportUsage = useUsageDataReporter();
	const { getTerm } = useTerminology();
	const itemWordsOf = useLevelItemWords();
	const [editing, setEditing] = useState<Editing | undefined>(undefined);
	const [asking, setAsking] = useState(false);
	const [saving, setSaving] = useState(false);
	const [refusal, setRefusal] = useState<string | undefined>(undefined);

	const fieldNames = Object.fromEntries(
		fields.map((field) => [field.id, field.displayName]),
	);
	const rows = rowsOfLevel(
		level.defaults,
		fieldNames,
		getTerm(TERMINOLOGY_KEYS.FEATURE),
	);

	// Only the settings whose field is read off one end of a link say which end; the Teams read the leaf level's tip.
	const tipTerms = directionTipTermsFrom(getTerm);
	const tipOf = (member: LevelDefaultSetting): FieldInfo | undefined => {
		if (member === "parentSources") {
			return parentSourcesTip(
				level.level === 1
					? "parentOverrideForTeams"
					: "parentOverrideForPortfolios",
				tracker,
				tipTerms,
			);
		}
		return member === "dependencyField"
			? directionTip("dependencyFieldForPortfolios", tracker, tipTerms)
			: undefined;
	};

	// The Teams' items are Work Items, but what a Team level default sizes or owns is their Features.
	const itemsItChanges =
		level.level === TEAM_LEVEL
			? getTerm(TERMINOLOGY_KEYS.FEATURES)
			: itemWordsOf(level.level).itemPlural;

	const startEditing = (member: LevelDefaultSetting) => {
		setRefusal(undefined);
		setEditing({
			member,
			sent: { [member]: level.defaults?.[member] ?? null },
			version,
		});
	};
	const edit = (sent: ILevelDefaultsEdit) =>
		setEditing((current) => current && { ...current, sent });
	const stopEditing = () => {
		setEditing(undefined);
		setRefusal(undefined);
	};

	// The question is gone before the save is sent, so the row the save dims stays in sight and in reach.
	const save = (current: Editing, startUpdates: boolean) => async () => {
		setAsking(false);
		setRefusal(undefined);
		setSaving(true);
		try {
			await connectionMappingService.saveLevelDefaults(
				connectionId,
				level.level,
				current.sent,
				current.version,
				startUpdates,
			);
			if (savedSeveralParentSources(level.defaults, current.sent)) {
				reportUsage({
					name: UsageDataEventName.ParentSourcesSavedWithSeveralEntries,
				});
			}
			setEditing(undefined);
			onSaved?.();
		} catch (error) {
			setRefusal(refusalOf(error));
		} finally {
			setSaving(false);
		}
	};

	const editorOf = (row: ILevelDefaultRow, current: Editing) => {
		if (row.member === "parentSources") {
			return (
				<ParentSourcesList
					owner={level.level === 1 ? "Team" : "Portfolio"}
					value={current.sent.parentSources ?? THE_OWN_PARENT_ALONE}
					tracker={tracker}
					additionalFieldDefinitions={fields}
					onChange={(list) => edit({ parentSources: [...list] })}
					info={tipOf("parentSources")}
				/>
			);
		}
		if (row.member === "estimation") {
			return (
				<EstimationDefaultEditor
					bundle={asEstimationDefault(current.sent.estimation)}
					chosenField={
						current.sent.estimation?.additionalFieldDefinitionId ?? null
					}
					additionalFields={fields}
					onChange={(bundle) => edit({ estimation: bundle })}
				/>
			);
		}
		const member = row.member;
		return (
			<FormSelectField<number>
				label={row.setting}
				value={current.sent[member] ?? ""}
				options={fields.map((field) => ({
					id: field.id,
					label: field.displayName,
				}))}
				onChange={(fieldId) => edit({ [member]: fieldId })}
				info={tipOf(member)}
			/>
		);
	};

	const rowOf = (row: ILevelDefaultRow) => {
		const tip = tipOf(row.member);
		if (editing?.member !== row.member) {
			return (
				<Box
					key={row.member}
					sx={{ display: "flex", alignItems: "center", gap: 2, py: 0.5 }}
				>
					<Box sx={{ display: "flex", alignItems: "center", minWidth: 180 }}>
						<Typography variant="body2">{row.setting}</Typography>
						{tip && (
							<InfoPopoverButton
								label={`About ${row.setting}`}
								text={tip.text}
								learnMoreUrl={tip.learnMoreUrl}
							/>
						)}
					</Box>
					<Typography variant="body2" sx={{ flex: 1 }}>
						{row.value}
					</Typography>
					<Button
						size="small"
						aria-label={`Edit ${row.setting}`}
						disabled={editing !== undefined}
						onClick={() => startEditing(row.member)}
					>
						Edit
					</Button>
				</Box>
			);
		}
		return (
			<Box key={row.member} sx={{ py: 1 }}>
				<WidgetBody
					widgetKey={`level-default-${level.level}-${row.member}`}
					status={saving ? "loading" : "ready"}
					hasContentToDim={true}
				>
					{editorOf(row, editing)}
				</WidgetBody>
				{refusal && <FormHelperText error>{refusal}</FormHelperText>}
				<Box sx={{ display: "flex", gap: 1, mt: 1 }}>
					<Button size="small" onClick={stopEditing} disabled={saving}>
						Cancel
					</Button>
					<Button
						size="small"
						variant="contained"
						onClick={() => setAsking(true)}
						disabled={saving}
					>
						Save
					</Button>
				</Box>
				{asking && (
					<UpdateQuestion
						open
						why={whyUpdateFor(
							editing.member,
							row.setting,
							words.unitPlural,
							itemsItChanges,
						)}
						onUpdate={save(editing, true)}
						onSaveOnly={save(editing, false)}
						onCancel={() => setAsking(false)}
					/>
				)}
			</Box>
		);
	};

	return (
		<Box
			component="section"
			aria-label={`${words.unitSingular} level defaults`}
		>
			<LevelSectionLabel>Defaults</LevelSectionLabel>
			{rows.map(rowOf)}
		</Box>
	);
}
