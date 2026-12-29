import {
	Box,
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	List,
	ListItem,
	ListItemText,
	ListSubheader,
	Typography,
} from "@mui/material";
import type React from "react";
import { useId, useRef, useState } from "react";
import GridSearchBox from "../../../../../components/Common/DataGrid/GridSearchBox";
import type { OfferedSection } from "./reportTypeSections";
import { groupsOf } from "./sectionPicking";
import { useSpokenLine } from "./useSpokenLine";

interface SectionPickerProps {
	offered: readonly OfferedSection[];
	/** The keys of the sections the report has already. */
	keysInReport: readonly string[];
	/** Whether a section can be in the report several times. */
	mayRepeat: boolean;
	onAdd: (key: string) => void;
	onClose: () => void;
}

/** Adds sections to the report, one after the other; it stays open until Done. */
const SectionPicker: React.FC<Readonly<SectionPickerProps>> = ({
	offered,
	keysInReport,
	mayRepeat,
	onAdd,
	onClose,
}) => {
	const titleId = useId();
	const [search, setSearch] = useState("");
	const { say, spokenLine } = useSpokenLine();
	const addButtons = useRef(new Map<string, HTMLButtonElement | null>());
	const doneButton = useRef<HTMLButtonElement>(null);

	const groups = groupsOf(offered, search);
	const isInReport = ({ key }: OfferedSection) => keysInReport.includes(key);
	const canBeAdded = (section: OfferedSection) =>
		section.notAddableBecause === undefined &&
		(mayRepeat || !isInReport(section));

	const add = (added: OfferedSection) => {
		onAdd(added.key);
		say(`${added.name} added`);
		if (mayRepeat) return;
		// The pressed button is about to go, and the keyboard would be lost with it.
		const listed = groups.flatMap(({ sections }) => sections);
		const next = listed.slice(listed.indexOf(added) + 1).find(canBeAdded);
		const nextButton = next && addButtons.current.get(next.key);
		(nextButton ?? doneButton.current)?.focus();
	};

	return (
		<Dialog
			open
			onClose={onClose}
			aria-labelledby={titleId}
			maxWidth="sm"
			fullWidth
		>
			<DialogTitle id={titleId}>Add sections</DialogTitle>
			<Box sx={{ px: 3, pb: 2 }}>
				<GridSearchBox
					placeholder="Search sections..."
					text={search}
					onTextChange={setSearch}
				/>
			</Box>
			<DialogContent dividers>
				{groups.length === 0 && (
					<Typography color="text.secondary">No section matches</Typography>
				)}
				{groups.map(({ heading, count, sections }) => (
					<List
						key={heading ?? ""}
						dense
						disablePadding
						subheader={
							heading === undefined ? undefined : (
								<ListSubheader disableGutters disableSticky>
									{`${heading} (${count})`}
								</ListSubheader>
							)
						}
					>
						{sections.map((section) => (
							<ListItem key={section.key} disableGutters sx={{ gap: 2 }}>
								<ListItemText
									primary={section.name}
									sx={{ overflowWrap: "anywhere" }}
								/>
								{isInReport(section) && (
									<Typography variant="body2" color="text.secondary">
										in report
									</Typography>
								)}
								{section.notAddableBecause !== undefined && (
									<Typography variant="body2" color="text.secondary">
										{section.notAddableBecause}
									</Typography>
								)}
								{canBeAdded(section) && (
									<Button
										size="small"
										ref={(button) => {
											addButtons.current.set(section.key, button);
										}}
										aria-label={`Add ${section.name}`}
										onClick={() => add(section)}
									>
										Add
									</Button>
								)}
							</ListItem>
						))}
					</List>
				))}
			</DialogContent>
			<DialogActions>
				<Button ref={doneButton} onClick={onClose}>
					Done
				</Button>
			</DialogActions>
			{spokenLine}
		</Dialog>
	);
};

export default SectionPicker;
