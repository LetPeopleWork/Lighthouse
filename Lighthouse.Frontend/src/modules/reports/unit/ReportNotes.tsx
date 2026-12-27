import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import {
	Accordion,
	AccordionDetails,
	AccordionSummary,
	Button,
	Stack,
	TextField,
	Typography,
} from "@mui/material";
import { useQueryClient } from "@tanstack/react-query";
import type React from "react";
import { useContext, useState } from "react";
import { WidgetBody } from "../../../pages/Common/MetricsView/WidgetShell";
import { queryStatusOf } from "../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import type { IReportOwner } from "../models/Report";
import type { IReportNote } from "../models/ReportNote";
import ReportNoteItem from "./ReportNoteItem";
import { refusalCopyOf } from "./reportNoteRefusalCopy";
import { reportNotesQueryKeyOf } from "./reportOwner";
import { useReportNotes } from "./useReportNotes";

const ReportNotes: React.FC<
	Readonly<{ owner: IReportOwner; reportId: number; mayWrite: boolean }>
> = ({ owner, reportId, mayWrite }) => {
	const { reportsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const reportUsage = useUsageDataReporter();
	const notes = useReportNotes(owner, reportId);
	const [text, setText] = useState("");
	const [refusal, setRefusal] = useState<string | undefined>();
	const [isSaving, setIsSaving] = useState(false);

	const status = queryStatusOf(notes.isFetching, notes.isError);
	const listed = notes.isError ? undefined : notes.data;

	const keepNotes = (change: (held: IReportNote[]) => IReportNote[]) =>
		queryClient.setQueryData<IReportNote[]>(
			reportNotesQueryKeyOf(owner, reportId),
			(held) => change(held ?? []),
		);

	const change = async (noteId: number, changedText: string) => {
		const changed = await reportsApi.updateNote(
			owner,
			reportId,
			noteId,
			changedText,
		);
		keepNotes((held) =>
			held.map((kept) => (kept.id === noteId ? changed : kept)),
		);
	};

	const remove = async (noteId: number) => {
		await reportsApi.deleteNote(owner, reportId, noteId);
		keepNotes((held) => held.filter((kept) => kept.id !== noteId));
	};

	const save = async () => {
		if (isSaving) {
			return;
		}
		setIsSaving(true);
		setRefusal(undefined);
		try {
			const saved = await reportsApi.addNote(owner, reportId, text);
			keepNotes((held) => [saved, ...held]);
			reportUsage({ name: UsageDataEventName.ReportNoteAdded });
			setText("");
		} catch (error_) {
			setRefusal(refusalCopyOf(error_));
		} finally {
			setIsSaving(false);
		}
	};

	const heading =
		status === "ready" && listed !== undefined
			? `Notes (${listed.length})`
			: "Notes";

	return (
		<Accordion
			variant="outlined"
			disableGutters
			data-testid="report-notes"
			slotProps={{ heading: { component: "h2" } }}
		>
			<AccordionSummary
				expandIcon={<ExpandMoreIcon />}
				data-testid="report-notes-toggle"
			>
				<Typography variant="h6" component="span">
					{heading}
				</Typography>
			</AccordionSummary>
			<AccordionDetails>
				<WidgetBody
					widgetKey="report-notes"
					status={status}
					hasContentToDim={listed !== undefined}
					loadingMessage="Loading notes"
					failureMessage="Could not load the notes"
					onRetry={() => notes.refetch()}
				>
					{listed !== undefined && (
						<Stack spacing={1.5}>
							{listed.length === 0 && (
								<Typography variant="body2" color="text.secondary">
									No notes yet.
								</Typography>
							)}
							{listed.map((note) => (
								<ReportNoteItem
									key={note.id}
									note={note}
									canChange={mayWrite && note.canModify === true}
									onChange={(changedText) => change(note.id, changedText)}
									onDelete={() => remove(note.id)}
								/>
							))}
							{mayWrite && (
								<Stack spacing={1} sx={{ alignItems: "flex-start" }}>
									<TextField
										multiline
										minRows={2}
										fullWidth
										label="Note"
										value={text}
										onChange={(event) => setText(event.target.value)}
										error={refusal !== undefined}
										helperText={refusal}
										slotProps={{
											htmlInput: { "data-testid": "report-note-input" },
										}}
									/>
									<Button
										variant="contained"
										size="small"
										disabled={isSaving}
										onClick={save}
										data-testid="save-report-note-button"
									>
										Add note
									</Button>
								</Stack>
							)}
						</Stack>
					)}
				</WidgetBody>
			</AccordionDetails>
		</Accordion>
	);
};

export default ReportNotes;
