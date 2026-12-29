import {
	Box,
	Divider,
	FormGroup,
	FormHelperText,
	Stack,
	TextField,
} from "@mui/material";
import type React from "react";
import { useState } from "react";
import MoveButtons from "../../../../../components/Common/MoveButtons/MoveButtons";
import type { ReportNotesInPdf } from "../../../models/Report";
import { visuallyHidden } from "../../panels/visuallyHidden";
import NotesInPdfChoice from "../NotesInPdfChoice";
import { NO_SECTION_SHOWN } from "../reportRefusalCopy";
import SectionRow from "./SectionRow";

const NAME_MAX_LENGTH = 200;

/** A section as the step lists it, in the report or not. */
export interface ListedSection {
	id: string;
	name: string;
	ticked: boolean;
	/** Why the section cannot be ticked, for one that cannot; it can still be unticked. */
	notAddableBecause?: string;
	/** What can be set inside the section. */
	settings?: React.ReactNode;
}

interface SectionsStepProps<TDraft> {
	draft: TDraft;
	onChange: (draft: TDraft) => void;
	disabled: boolean;
	/** Every section the step lists, in the report's order. */
	sections: readonly ListedSection[];
	/** Whether the report shows no section, which it may not be saved with. */
	isEmpty: boolean;
	withTicked: (draft: TDraft, id: string, ticked: boolean) => TDraft;
	withMoved: (draft: TDraft, id: string, direction: "up" | "down") => TDraft;
	nameOf: (draft: TDraft) => string;
	withName: (draft: TDraft, name: string) => TDraft;
	notesInPdfOf: (draft: TDraft) => ReportNotesInPdf;
	withNotesInPdf: (draft: TDraft, choice: ReportNotesInPdf) => TDraft;
}

/** The step every type of report has: its sections and their order, the notes in the PDF, and its name. */
const SectionsStep = <TDraft,>({
	draft,
	onChange,
	disabled,
	sections,
	isEmpty,
	withTicked,
	withMoved,
	nameOf,
	withName,
	notesInPdfOf,
	withNotesInPdf,
}: Readonly<SectionsStepProps<TDraft>>) => {
	const [moveAnnouncement, setMoveAnnouncement] = useState("");
	const lastPosition = sections.length - 1;

	const move = (position: number, direction: "up" | "down") => {
		const { id, name } = sections[position];
		const place = position + (direction === "up" ? 0 : 2);
		setMoveAnnouncement(`${name} is now ${place} of ${sections.length}`);
		onChange(withMoved(draft, id, direction));
	};

	return (
		<Stack spacing={2}>
			<FormGroup>
				<Stack divider={<Divider />}>
					{sections.map((section, position) => (
						<SectionRow
							key={section.id}
							name={section.name}
							ticked={section.ticked}
							notAddableBecause={section.notAddableBecause}
							disabled={disabled}
							onTick={(ticked) =>
								onChange(withTicked(draft, section.id, ticked))
							}
							moveButtons={
								<MoveButtons
									name={section.name}
									position={position}
									canMoveUp={!disabled && position > 0}
									canMoveDown={!disabled && position < lastPosition}
									onMoveUp={() => move(position, "up")}
									onMoveDown={() => move(position, "down")}
								/>
							}
						>
							{section.settings}
						</SectionRow>
					))}
				</Stack>
				{isEmpty && <FormHelperText error>{NO_SECTION_SHOWN}</FormHelperText>}
			</FormGroup>
			<Box role="status" sx={visuallyHidden}>
				{moveAnnouncement}
			</Box>
			<NotesInPdfChoice
				choice={notesInPdfOf(draft)}
				disabled={disabled}
				onChoose={(choice) => onChange(withNotesInPdf(draft, choice))}
			/>
			<TextField
				label="Name"
				value={nameOf(draft)}
				disabled={disabled}
				slotProps={{ htmlInput: { maxLength: NAME_MAX_LENGTH } }}
				onChange={(event) => onChange(withName(draft, event.target.value))}
			/>
		</Stack>
	);
};

export default SectionsStep;
