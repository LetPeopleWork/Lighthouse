import AddIcon from "@mui/icons-material/Add";
import {
	Box,
	Button,
	Divider,
	Stack,
	TextField,
	Typography,
} from "@mui/material";
import { useRef, useState } from "react";
import MoveButtons from "../../../../../components/Common/MoveButtons/MoveButtons";
import { useTerminology } from "../../../../../services/TerminologyContext";
import type { IReportOwner } from "../../../models/Report";
import NotesInPdfChoice from "../NotesInPdfChoice";
import type { ReportTypeStepProps } from "../reportTypeStepProps";
import type { ReportTypeSections } from "./reportTypeSections";
import SectionPicker from "./SectionPicker";
import SectionRow from "./SectionRow";
import { useSpokenLine } from "./useSpokenLine";

const NAME_MAX_LENGTH = 200;

const useNoUnitContext = () => ({});

interface SectionsStepProps<TDraft> extends ReportTypeStepProps<TDraft> {
	/** What the type of the report says about its sections. */
	type: ReportTypeSections<TDraft>;
}

/** The step every type of report has: its sections and their order, the notes in the PDF, and its name. */
const SectionsStep = <TDraft,>({
	type,
	owner,
	templates,
	draft,
	onChange,
	notesInPdf,
	onNotesInPdfChange,
	disabled,
	itemWords,
}: Readonly<SectionsStepProps<TDraft>>) => {
	const { getTerm } = useTerminology();
	const { say, spokenLine } = useSpokenLine();
	const [isPicking, setIsPicking] = useState(false);
	const addButton = useRef<HTMLButtonElement>(null);
	const removeButtons = useRef(new Map<string, HTMLButtonElement | null>());

	const [openSection, setOpenSection] = useState<string | null>(null);
	// The type of a step never changes while it is up, so this is the same hook on every draw.
	const useUnitContext = (owner && type.useUnitContext) || useNoUnitContext;

	const context = {
		templates,
		getTerm,
		itemWords,
		unit: owner,
		...useUnitContext(owner as IReportOwner),
	};
	const sections = type.inReport(draft, context);
	const lastPosition = sections.length - 1;
	const { Settings } = type;

	const move = (position: number, direction: "up" | "down") => {
		const { id, name } = sections[position];
		const place = position + (direction === "up" ? 0 : 2);
		say(`${name} is now ${place} of ${sections.length}`);
		onChange(type.move(draft, context, id, direction));
	};

	const remove = (position: number) => {
		const { id, name } = sections[position];
		say(`${name} removed`);
		onChange(type.remove(draft, context, id));
		// The pressed button is about to go, and the keyboard would be lost with it.
		const neighbour = sections[position + 1] ?? sections[position - 1];
		const itsButton = neighbour && removeButtons.current.get(neighbour.id);
		(itsButton ?? addButton.current)?.focus();
	};

	return (
		<Stack spacing={2}>
			{sections.length === 0 ? (
				<Typography color="text.secondary">No sections yet</Typography>
			) : (
				<Stack divider={<Divider />}>
					{sections.map(({ id, name, title }, position) => {
						const settings = Settings && (
							<Settings
								sectionId={id}
								draft={draft}
								onChange={onChange}
								context={context}
								disabled={disabled}
							/>
						);
						return (
							<SectionRow
								key={id}
								name={name}
								underTheRow={
									type.settingsOpenUnderTheRow
										? {
												isOpen: openSection === id,
												onToggle: () =>
													setOpenSection(openSection === id ? null : id),
												content: settings,
											}
										: undefined
								}
								disabled={disabled}
								onRemove={() => remove(position)}
								removeButtonRef={(button) => {
									removeButtons.current.set(id, button);
								}}
								moveButtons={
									<MoveButtons
										name={name}
										position={position}
										canMoveUp={!disabled && position > 0}
										canMoveDown={!disabled && position < lastPosition}
										onMoveUp={() => move(position, "up")}
										onMoveDown={() => move(position, "down")}
									/>
								}
							>
								{type.settingsOpenUnderTheRow
									? title && (
											<Typography color="text.secondary" sx={{ py: 1 }}>
												{title}
											</Typography>
										)
									: settings}
							</SectionRow>
						);
					})}
				</Stack>
			)}
			<Box>
				<Button
					ref={addButton}
					startIcon={<AddIcon />}
					disabled={disabled}
					onClick={() => setIsPicking(true)}
				>
					Add sections
				</Button>
			</Box>
			{spokenLine}
			{isPicking && (
				<SectionPicker
					offered={type.offered(draft, context)}
					keysInReport={sections.map(({ key }) => key)}
					mayRepeat={type.mayRepeat}
					onAdd={(key) => onChange(type.add(draft, context, key))}
					onClose={() => setIsPicking(false)}
				/>
			)}
			<NotesInPdfChoice
				choice={notesInPdf}
				disabled={disabled}
				onChoose={onNotesInPdfChange}
			/>
			<TextField
				label="Name"
				value={type.nameOf(draft, context)}
				disabled={disabled}
				slotProps={{ htmlInput: { maxLength: NAME_MAX_LENGTH } }}
				onChange={(event) => onChange(type.withName(draft, event.target.value))}
			/>
		</Stack>
	);
};

export default SectionsStep;
