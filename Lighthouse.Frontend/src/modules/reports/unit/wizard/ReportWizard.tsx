import { Dialog, DialogTitle } from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import type React from "react";
import { useContext, useState } from "react";
import { useNavigate } from "react-router";
import WizardStepperFrame from "../../../../components/Common/CreateWizards/WizardStepperFrame";
import { useLevelWords } from "../../../../hooks/useLevelWords";
import { queryStatusOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../../services/UsageData/usageDataReporter";
import { reportFailedNavigation } from "../../../../utils/navigation";
import type {
	IReportOwner,
	IReportTemplates,
	OpenedReport,
	ReportChange,
} from "../../models/Report";
import { createdReportEventOf } from "../createdReportEvent";
import {
	ALL_REPORTS_QUERY_KEY,
	reportPathOf,
	reportQueryKeyOf,
	reportsQueryKeyOf,
} from "../reportOwner";
import { useItemWordsOfUnit } from "./itemWordsOfUnit";
import { requestWithNotes, type WithoutNotesInPdf } from "./notesInPdf";
import { newReportInTheMaking, reportBeingChanged } from "./reportInTheMaking";
import { refusalCopyFor, useRefusalWords } from "./reportRefusalCopy";
import { startingTypeOf } from "./reportTypes";
import {
	firstStepOf,
	isThenBeforeCutoff,
	saveFailureCopyFor,
	startsOfferedAt,
	TYPE_STEP,
} from "./reportWizardRules";
import StartFrom from "./StartFrom";
import TypeStep from "./TypeStep";
import { useNotesInPdf } from "./useNotesInPdf";

const NONE_FULL: readonly string[] = [];

const TITLE_ID = "report-wizard-title";

const CREATING = { title: "Create Report", action: "Create" };
const EDITING = { title: "Edit report", action: "Save" };

interface ReportWizardProps {
	owner: IReportOwner;
	/** The unit's name, which a refusal of the window names. */
	ownerName?: string;
	onClose: () => void;
	/** The report as it was read, when the wizard changes it instead of creating one. */
	editing?: OpenedReport;
	/** The types the unit already has its one free report of, as the server names them. */
	fullTypes?: readonly string[];
}

/** Creates a report, or edits one: the Type first, then the steps that Type adds. */
const ReportWizard: React.FC<Readonly<ReportWizardProps>> = ({
	owner,
	ownerName,
	onClose,
	editing,
	fullTypes = NONE_FULL,
}) => {
	const { reportsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const navigate = useNavigate();
	const reportUsage = useUsageDataReporter();
	const itemWords = useItemWordsOfUnit(owner);
	const { getTerm } = useTerminology();
	const isEditing = editing !== undefined;
	const [activeStep, setActiveStep] = useState(firstStepOf(isEditing));
	const words = isEditing ? EDITING : CREATING;
	const [report, setReport] = useState(() =>
		editing === undefined
			? newReportInTheMaking(startingTypeOf(fullTypes))
			: reportBeingChanged(editing),
	);
	const { notesInPdf, touched, onNotesInPdfChange } = useNotesInPdf(
		editing?.notesInPdf,
	);
	const [isSubmitting, setIsSubmitting] = useState(false);
	const [refusal, setRefusal] = useState<string | null>(null);

	// Today and the bounds are the server's; an answer kept from an earlier opening may name yesterday.
	const { data, isFetching, isError, refetch } = useQuery({
		queryKey: ["reportTemplates", owner.level, owner.id],
		queryFn: () => reportsApi.getTemplates(owner),
		staleTime: 0,
		refetchOnMount: "always",
		refetchOnWindowFocus: false,
	});

	const status = queryStatusOf(isFetching, isError);
	const templates = status === "ready" ? data : undefined;
	const current = report.stepAt(activeStep - 1);
	const isFrozen = isEditing && current?.frozenOnEdit === true;
	const isLastStep = activeStep === report.stepLabels.length;
	const mayHaveTheType = isEditing || !fullTypes.includes(report.type);
	const isComplete =
		current === undefined
			? templates !== undefined && mayHaveTheType
			: current.canMoveOn(isFrozen, templates);

	const ownerTerm = useLevelWords()(owner.level).unitSingular;
	const wordsFor = useRefusalWords(owner, ownerName);
	const refusalWordsFor = (bounds: IReportTemplates) => ({
		...wordsFor(bounds, report.windowLengthDays),
		typeTitle: report.title,
	});

	const startSubmitting = () => {
		setIsSubmitting(true);
		setRefusal(null);
	};

	const refuse = (copy: string) => {
		setRefusal(copy);
		setIsSubmitting(false);
	};

	const create = async (bounds: IReportTemplates) => {
		startSubmitting();
		const request = requestWithNotes(report.toNewReport(bounds), touched);
		let reportId: number;
		try {
			reportId = await reportsApi.createReport(owner, request);
		} catch (error) {
			refuse(refusalCopyFor(error, refusalWordsFor(bounds)));
			// The oldest kept day has moved on since the wizard opened; ask again so Then's own check agrees.
			if (isThenBeforeCutoff(error)) {
				refetch().catch(() => undefined);
			}
			return;
		}

		reportUsage(createdReportEventOf(request));
		await Promise.all([
			queryClient.invalidateQueries({ queryKey: reportsQueryKeyOf(owner) }),
			queryClient.invalidateQueries({ queryKey: ALL_REPORTS_QUERY_KEY }),
		]);
		onClose();
		reportFailedNavigation(navigate(reportPathOf(owner, reportId)));
	};

	const save = async (
		{ id, concurrencyToken }: OpenedReport,
		change: WithoutNotesInPdf<ReportChange>,
		bounds: IReportTemplates,
	) => {
		startSubmitting();
		let saved: OpenedReport;
		try {
			saved = await reportsApi.editReport(owner, id, {
				...requestWithNotes(change, touched),
				concurrencyToken,
			});
		} catch (error) {
			refuse(saveFailureCopyFor(error, refusalWordsFor(bounds)));
			return;
		}

		// The saved report carries the new token, so the next edit is not refused as somebody else's change.
		queryClient.setQueryData(reportQueryKeyOf(owner, id), saved);
		// Not awaited: the page shows the saved report, dimmed, while it is read again.
		queryClient
			.invalidateQueries({ queryKey: reportQueryKeyOf(owner, id) })
			.catch(() => undefined);
		queryClient
			.invalidateQueries({ queryKey: reportsQueryKeyOf(owner) })
			.catch(() => undefined);
		queryClient
			.invalidateQueries({ queryKey: ALL_REPORTS_QUERY_KEY })
			.catch(() => undefined);
		onClose();
	};

	const submit = (bounds: IReportTemplates) =>
		editing === undefined
			? create(bounds)
			: save(editing, report.toChange(bounds), bounds);

	return (
		<Dialog
			open
			onClose={isSubmitting ? undefined : onClose}
			aria-labelledby={TITLE_ID}
			maxWidth="md"
			fullWidth
		>
			<DialogTitle id={TITLE_ID}>{words.title}</DialogTitle>
			<WizardStepperFrame
				steps={["Type", ...report.stepLabels]}
				activeStep={activeStep}
				busy={false}
				navigationDisabled={isSubmitting}
				onCancel={onClose}
				onBack={
					activeStep > TYPE_STEP
						? () => setActiveStep(activeStep - 1)
						: undefined
				}
				next={
					isLastStep
						? undefined
						: {
								label: "Next",
								onClick: () => setActiveStep(activeStep + 1),
								disabled: !isComplete,
							}
				}
				primaryAction={
					isLastStep && templates !== undefined
						? {
								label: words.action,
								onClick: () => submit(templates),
								disabled: !isComplete || isSubmitting,
							}
						: undefined
				}
				error={refusal === null ? null : { message: refusal }}
			>
				{current === undefined || templates === undefined ? (
					<TypeStep
						status={status}
						chosen={report.type}
						onChoose={(type) => setReport(newReportInTheMaking(type))}
						full={fullTypes}
						ownerTerm={ownerTerm}
						onRetry={() => refetch()}
						frozen={isEditing}
					/>
				) : (
					<>
						<StartFrom
							starts={startsOfferedAt(report.starts, activeStep, isEditing)}
							chosen={report.startedFrom}
							onChoose={(key) =>
								setReport(report.startFrom(key, { templates, getTerm }))
							}
							disabled={isSubmitting}
						/>
						{current.contentWith({
							owner,
							templates,
							onChange: setReport,
							notesInPdf,
							onNotesInPdfChange,
							disabled: isSubmitting,
							frozen: isFrozen,
							ownerName,
							itemWords,
						})}
					</>
				)}
			</WizardStepperFrame>
		</Dialog>
	);
};

export default ReportWizard;
