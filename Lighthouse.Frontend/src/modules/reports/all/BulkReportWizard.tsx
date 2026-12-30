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
import WizardStepperFrame from "../../../components/Common/CreateWizards/WizardStepperFrame";
import { useLevels } from "../../../hooks/useLevels";
import type { ILevel } from "../../../models/Levels/Level";
import { useTerminology } from "../../../services/TerminologyContext";
import type { IReportTemplates, ReportNotesInPdf } from "../models/Report";
import type {
	IReportCreationOptions,
	IReportCreationOwner,
} from "../models/ReportsAcrossOwners";
import { ownerOfReport, roleOfOwner } from "../unit/reportOwner";
import { requestWithNotes } from "../unit/wizard/notesInPdf";
import {
	newReportForUnitsInTheMaking,
	type ReportInTheMaking,
} from "../unit/wizard/reportInTheMaking";
import {
	definitionOf,
	startingTypeOf,
	templatesForOwnersOf,
	typesForSeveralUnits,
} from "../unit/wizard/reportTypes";
import { startsOfferedAt } from "../unit/wizard/reportWizardRules";
import StartFrom from "../unit/wizard/StartFrom";
import TypeStep from "../unit/wizard/TypeStep";
import type { ThenAndNowDraft } from "../unit/wizard/thenAndNow/thenAndNowDraft";
import { useNotesInPdf } from "../unit/wizard/useNotesInPdf";
import BulkResult from "./BulkResult";
import {
	createActionOf,
	nextActionOf,
	ownerStepOf,
	runOf,
	stepLabelsOf,
	TYPE_STEP,
	unitsToCreateOn,
	withToggled,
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

type IsAdmin = (ownerId: number) => boolean;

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
	report: ReportInTheMaking;
	onChange: (report: ReportInTheMaking) => void;
	notesInPdf: ReportNotesInPdf;
	onNotesInPdfChange: (choice: ReportNotesInPdf) => void;
	ownersStatus: OwnersStatus;
	onRetryOwners: () => void;
	groups: readonly OwnersOnLevel[];
	picked: ReadonlySet<string>;
	limitOf: OwnerLimitOf;
	onToggle: (owner: IReportCreationOwner) => void;
	onSelectAll: (owners: readonly IReportCreationOwner[]) => void;
}

const StepContent: React.FC<Readonly<StepContentProps>> = ({
	activeStep,
	templates,
	report,
	onChange,
	notesInPdf,
	onNotesInPdfChange,
	ownersStatus,
	onRetryOwners,
	groups,
	picked,
	limitOf,
	onToggle,
	onSelectAll,
}) => {
	const { getTerm } = useTerminology();
	if (activeStep === ownerStepOf(report)) {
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
				stepCount={stepLabelsOf(report).length}
				disabled={false}
			/>
		);
	}
	const step = report.stepAt(activeStep - 1);
	if (step === undefined) {
		return (
			<TypeStep
				status="ready"
				chosen={report.type}
				offered={typesForSeveralUnits}
				onChoose={(type) => onChange(newReportForUnitsInTheMaking(type))}
				onRetry={() => undefined}
			/>
		);
	}
	return (
		<>
			<StartFrom
				starts={startsOfferedAt(report.starts, activeStep, false)}
				chosen={report.startedFrom}
				onChoose={(key) =>
					onChange(report.startFrom(key, { templates, getTerm }))
				}
				disabled={false}
			/>
			{step.contentWith({
				templates,
				onChange,
				notesInPdf,
				onNotesInPdfChange,
				disabled: false,
				windowPresets: definitionOf(report.type).forOwners?.windowPresets,
				forSeveralOwners: true,
			})}
		</>
	);
};

/** Only a frozen window can reach back past what a unit keeps. */
const limitOfReport = (
	report: ReportInTheMaking,
	templates: IReportTemplates,
): OwnerLimitOf =>
	report.type === "then-and-now"
		? limitOfFor(report.draft as ThenAndNowDraft, templates)
		: () => null;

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
	// The server lists the units the user may create on, so their levels are what every start must fit.
	const templates = useMemo(
		() =>
			templatesForOwnersOf(
				options,
				options.owners.map((unit) => roleOfOwner(ownerOfReport(unit))),
			),
		[options],
	);
	const levels = useLevels();
	const isAdminOf = useCallback(
		(owner: IReportCreationOwner) =>
			roleOfOwner(ownerOfReport(owner)) === "leaf"
				? isLeafUnitAdmin(owner.ownerId)
				: isUpperUnitAdmin(owner.ownerId),
		[isLeafUnitAdmin, isUpperUnitAdmin],
	);
	const groups = useMemo(
		() =>
			unitsToCreateOn(options.owners, levels.answer ?? NO_LEVELS, isAdminOf),
		[options.owners, levels.answer, isAdminOf],
	);
	const listStatus = ownersStatusWith(ownersStatus, levels);
	const retryList = () => {
		onRetryOwners();
		levels.askAgain();
	};
	const creation = useBulkReportCreation();
	const [activeStep, setActiveStep] = useState(TYPE_STEP);
	const [report, setReport] = useState(() =>
		newReportForUnitsInTheMaking(startingTypeOf([])),
	);
	const { notesInPdf, touched, onNotesInPdfChange } = useNotesInPdf();
	const [picked, setPicked] = useState<ReadonlySet<string>>(new Set());

	const toggle = (owner: IReportCreationOwner) =>
		setPicked(withToggled(picked, ownerKeyOf(owner)));

	const limitOf = limitOfReport(report, templates);
	const isOwnerStep = activeStep === ownerStepOf(report);
	const allOwners = groups.flatMap(({ owners }) => owners);

	// A pick the new window cannot hold is dropped for good, not merely hidden until the window shortens again.
	const changeReport = (next: ReportInTheMaking) => {
		setReport(next);
		setPicked(
			picksThatCanStillHold(allOwners, picked, limitOfReport(next, templates)),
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
			...requestWithNotes(report.toNewReport(templates), touched),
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
					steps={stepLabelsOf(report)}
					activeStep={activeStep}
					busy={false}
					onCancel={onClose}
					onBack={
						activeStep > TYPE_STEP
							? () => setActiveStep(activeStep - 1)
							: undefined
					}
					next={nextActionOf(activeStep, report, templates, () =>
						setActiveStep(activeStep + 1),
					)}
					primaryAction={createActionOf(
						isOwnerStep,
						pickedOwners.length,
						listStatus,
						create,
					)}
				>
					<StepContent
						activeStep={activeStep}
						templates={templates}
						report={report}
						onChange={changeReport}
						notesInPdf={notesInPdf}
						onNotesInPdfChange={onNotesInPdfChange}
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
