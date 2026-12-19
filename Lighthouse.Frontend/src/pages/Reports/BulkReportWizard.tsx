import {
	Button,
	CircularProgress,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	Typography,
} from "@mui/material";
import type React from "react";
import { useCallback, useMemo, useState } from "react";
import WizardStepperFrame from "../../components/Common/CreateWizards/WizardStepperFrame";
import { useLevels } from "../../hooks/useLevels";
import {
	type ILevel,
	LEAF_UNITS_PLACE,
	PLACE_RIGHT_ABOVE_THE_LEAF_UNITS,
} from "../../models/Levels/Level";
import { TEAM_LEVEL } from "../../models/Mapping/UnitLevel";
import type { IReportTemplates } from "../../models/Reports/Report";
import type {
	IReportCreationOptions,
	IReportCreationOwner,
} from "../../models/Reports/ReportsAcrossOwners";
import { ownerOfReport, roleOfOwner } from "../Common/Reports/reportOwner";
import { templatesForOwnersOf } from "../Common/Reports/wizard/reportTypes";
import TypeStep from "../Common/Reports/wizard/TypeStep";
import BulkResult from "./BulkResult";
import {
	chosen,
	createActionOf,
	type Draft,
	nextActionOf,
	OWNER_STEP,
	runOf,
	STEP_LABELS,
	TYPE_STEP,
	type,
	typeStepAt,
} from "./bulkWizardSteps";
import OwnerStep, {
	type OwnerLimitOf,
	type OwnersOnLevel,
	type OwnersStatus,
	ownerKeyOf,
} from "./OwnerStep";
import {
	holdableOwners,
	limitOfFor,
	pickedOwnersOf,
	picksThatCanStillHold,
} from "./ownerLimitOfWindow";
import { useBulkReportCreation } from "./useBulkReportCreation";

const TITLE_ID = "bulk-report-wizard-title";

const byName = (left: IReportCreationOwner, right: IReportCreationOwner) =>
	left.ownerName.localeCompare(right.ownerName);

type IsAdmin = (ownerId: number) => boolean;

/** A level's place counted from the leaf units; a level the structure does not name sits by its kind, leaf or upper. */
const placeOf = (levels: readonly ILevel[], level: number): number =>
	levels.find((each) => each.level === level)?.ordinal ??
	(level === TEAM_LEVEL ? LEAF_UNITS_PLACE : PLACE_RIGHT_ABOVE_THE_LEAF_UNITS);

/** The owners the reader may create on, one group per level that holds any, the top level first, as the owner step lists them. */
const useOwnersToCreateOn = (
	options: IReportCreationOptions,
	levels: readonly ILevel[],
	isAdminOf: (owner: IReportCreationOwner) => boolean,
): OwnersOnLevel[] =>
	useMemo(() => {
		const perLevel = new Map<number, IReportCreationOwner[]>();
		for (const owner of options.owners.filter(isAdminOf).sort(byName)) {
			const onLevel = perLevel.get(owner.ownerLevel) ?? [];
			onLevel.push(owner);
			perLevel.set(owner.ownerLevel, onLevel);
		}
		return [...perLevel]
			.map(([level, owners]) => ({ level, owners }))
			.sort(
				(upper, lower) =>
					placeOf(levels, lower.level) - placeOf(levels, upper.level),
			);
	}, [options.owners, levels, isAdminOf]);

const NO_LEVELS: readonly ILevel[] = [];

/** The owners can only be listed once both the reader's roles and the levels that name the groups are known. */
const ownersStatusWith = (
	rolesStatus: OwnersStatus,
	levels: ReturnType<typeof useLevels>,
): OwnersStatus => {
	if (rolesStatus === "failed" || levels.isFailed) return "failed";
	if (rolesStatus === "loading" || levels.answer === undefined)
		return "loading";
	return "ready";
};

interface StepContentProps {
	activeStep: number;
	templates: IReportTemplates;
	draft: Draft;
	onChange: (draft: Draft) => void;
	ownersStatus: OwnersStatus;
	onRetryOwners: () => void;
	groups: readonly OwnersOnLevel[];
	picked: ReadonlySet<string>;
	limitOf: OwnerLimitOf;
	onToggle: (owner: IReportCreationOwner) => void;
	onSelectAll: (owners: readonly IReportCreationOwner[]) => void;
}

/** No owner is known while the report is configured; the window steps ask for none of an owner's own. */
const NO_OWNER_YET = { level: TEAM_LEVEL, id: 0 } as const;

const StepContent: React.FC<Readonly<StepContentProps>> = ({
	activeStep,
	templates,
	draft,
	onChange,
	ownersStatus,
	onRetryOwners,
	groups,
	picked,
	limitOf,
	onToggle,
	onSelectAll,
}) => {
	if (activeStep === OWNER_STEP) {
		return (
			<OwnerStep
				ownersStatus={ownersStatus}
				onRetry={onRetryOwners}
				groups={groups}
				picked={picked}
				limitOf={limitOf}
				onToggle={onToggle}
				onSelectAll={onSelectAll}
				stepNumber={activeStep + 1}
				stepCount={STEP_LABELS.length}
				disabled={false}
			/>
		);
	}
	const step = typeStepAt(activeStep);
	if (step === undefined) {
		return (
			<TypeStep status="ready" chosen={chosen} onRetry={() => undefined} />
		);
	}
	const Component = step.component;
	return (
		<Component
			owner={NO_OWNER_YET}
			templates={templates}
			draft={draft}
			onChange={onChange}
			disabled={false}
			windowPresets={type.forOwners.windowPresets}
			forSeveralOwners
		/>
	);
};

interface ReadyWizardProps {
	options: IReportCreationOptions;
	isLeafUnitAdmin: IsAdmin;
	isUpperUnitAdmin: IsAdmin;
	ownersStatus: OwnersStatus;
	onRetryOwners: () => void;
	onClose: () => void;
}

/** One report, configured once, created for every unit picked; the single wizard's steps, then the owners. */
const ReadyWizard: React.FC<Readonly<ReadyWizardProps>> = ({
	options,
	isLeafUnitAdmin,
	isUpperUnitAdmin,
	ownersStatus,
	onRetryOwners,
	onClose,
}) => {
	const templates = useMemo(() => templatesForOwnersOf(options), [options]);
	const levels = useLevels();
	const isAdminOf = useCallback(
		(owner: IReportCreationOwner) =>
			roleOfOwner(ownerOfReport(owner)) === "leaf"
				? isLeafUnitAdmin(owner.ownerId)
				: isUpperUnitAdmin(owner.ownerId),
		[isLeafUnitAdmin, isUpperUnitAdmin],
	);
	const groups = useOwnersToCreateOn(
		options,
		levels.answer ?? NO_LEVELS,
		isAdminOf,
	);
	const listStatus = ownersStatusWith(ownersStatus, levels);
	const retryList = () => {
		onRetryOwners();
		levels.askAgain();
	};
	const creation = useBulkReportCreation();
	const [activeStep, setActiveStep] = useState(TYPE_STEP);
	const [draft, setDraft] = useState(type.forOwners.newDraft);
	const [picked, setPicked] = useState<ReadonlySet<string>>(new Set());

	const toggle = (owner: IReportCreationOwner) => {
		const next = new Set(picked);
		const key = ownerKeyOf(owner);
		if (!next.delete(key)) next.add(key);
		setPicked(next);
	};

	const limitOf = limitOfFor(draft, templates);
	const allOwners = groups.flatMap(({ owners }) => owners);

	// A pick the new window cannot hold is dropped for good, not merely hidden until the window shortens again.
	const changeDraft = (next: Draft) => {
		setDraft(next);
		setPicked(
			picksThatCanStillHold(allOwners, picked, limitOfFor(next, templates)),
		);
	};

	const selectAll = (owners: readonly IReportCreationOwner[]) =>
		setPicked(
			new Set([
				...picked,
				...holdableOwners(owners, limitOf).map((owner) => ownerKeyOf(owner)),
			]),
		);

	const pickedOwners = pickedOwnersOf(allOwners, picked, limitOf);
	const pickedKeys = new Set(pickedOwners.map(ownerKeyOf));
	const pickedNames = useMemo(
		() =>
			new Map(
				options.owners
					.filter((owner) => picked.has(ownerKeyOf(owner)))
					.map((owner): [string, string] => [
						ownerKeyOf(owner),
						owner.ownerName,
					]),
			),
		[options.owners, picked],
	);

	const create = () =>
		creation.mutate({
			...type.forOwners.toNewReport(draft, templates),
			owners: pickedOwners.map(({ ownerLevel, ownerId }) => ({
				ownerLevel,
				ownerId,
			})),
		});

	const run = runOf(creation);

	return (
		<Dialog
			open
			onClose={run?.status === "pending" ? undefined : onClose}
			aria-labelledby={TITLE_ID}
			maxWidth="md"
			fullWidth
		>
			<DialogTitle id={TITLE_ID}>Create reports</DialogTitle>
			{run === null ? (
				<WizardStepperFrame
					steps={STEP_LABELS}
					activeStep={activeStep}
					busy={false}
					onCancel={onClose}
					onBack={
						activeStep > TYPE_STEP
							? () => setActiveStep(activeStep - 1)
							: undefined
					}
					next={nextActionOf(activeStep, draft, templates, () =>
						setActiveStep(activeStep + 1),
					)}
					primaryAction={createActionOf(
						activeStep,
						pickedOwners.length,
						listStatus,
						create,
					)}
				>
					<StepContent
						activeStep={activeStep}
						templates={templates}
						draft={draft}
						onChange={changeDraft}
						ownersStatus={listStatus}
						onRetryOwners={retryList}
						groups={groups}
						picked={pickedKeys}
						limitOf={limitOf}
						onToggle={toggle}
						onSelectAll={selectAll}
					/>
				</WizardStepperFrame>
			) : (
				<BulkResult
					count={pickedOwners.length}
					minimumLengthDays={options.minimumLengthDays}
					run={run}
					pickedNames={pickedNames}
					onDone={onClose}
				/>
			)}
		</Dialog>
	);
};

const OPTIONS_COULD_NOT_LOAD = "What a report needs couldn't be loaded.";

interface CouldNotLoadProps {
	retrying: boolean;
	onRetry: () => void;
	onClose: () => void;
}

/** No step is shown without what a report needs: the reader may only leave or ask again. */
const CouldNotLoad: React.FC<Readonly<CouldNotLoadProps>> = ({
	retrying,
	onRetry,
	onClose,
}) => (
	<Dialog open onClose={onClose} aria-labelledby={TITLE_ID} maxWidth="sm">
		<DialogTitle id={TITLE_ID}>What a report needs</DialogTitle>
		<DialogContent>
			<Typography color={retrying ? "text.disabled" : undefined}>
				{OPTIONS_COULD_NOT_LOAD}
			</Typography>
		</DialogContent>
		<DialogActions>
			<Button onClick={onClose}>Cancel</Button>
			<Button
				variant="contained"
				onClick={onRetry}
				disabled={retrying}
				startIcon={retrying ? <CircularProgress size={20} /> : undefined}
			>
				Retry
			</Button>
		</DialogActions>
	</Dialog>
);

interface BulkReportWizardProps {
	/** Undefined when it could not be loaded, or while Retry asks again. */
	options: IReportCreationOptions | undefined;
	/** The page's own read of the viewer's roles, so the wizard lists only the units the viewer is Admin of from its first frame. */
	isLeafUnitAdmin: IsAdmin;
	isUpperUnitAdmin: IsAdmin;
	/** Whether the viewer's roles are on their way, could not be loaded, or are known, so the owner step never lists on a guess. */
	ownersStatus: OwnersStatus;
	onRetryOwners: () => void;
	retrying: boolean;
	onRetry: () => void;
	onClose: () => void;
}

const BulkReportWizard: React.FC<Readonly<BulkReportWizardProps>> = ({
	options,
	isLeafUnitAdmin,
	isUpperUnitAdmin,
	ownersStatus,
	onRetryOwners,
	retrying,
	onRetry,
	onClose,
}) =>
	options === undefined ? (
		<CouldNotLoad retrying={retrying} onRetry={onRetry} onClose={onClose} />
	) : (
		<ReadyWizard
			options={options}
			isLeafUnitAdmin={isLeafUnitAdmin}
			isUpperUnitAdmin={isUpperUnitAdmin}
			ownersStatus={ownersStatus}
			onRetryOwners={onRetryOwners}
			onClose={onClose}
		/>
	);

export default BulkReportWizard;
