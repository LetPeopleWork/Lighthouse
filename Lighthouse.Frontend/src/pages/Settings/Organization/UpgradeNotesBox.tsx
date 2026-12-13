import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Stack from "@mui/material/Stack";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useState } from "react";
import { Link as RouterLink } from "react-router";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import { usePageFreshQuery } from "../../../hooks/usePageFreshQuery";
import { useRbac } from "../../../hooks/useRbac";
import type {
	IMovedItemNote,
	INeedsItemTypesNote,
	ITypeOnBothLevelsNote,
} from "../../../models/Levels/UpgradeNotes";
import {
	PORTFOLIO_LEVEL,
	TEAM_LEVEL,
	type UnitLevel,
} from "../../../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IUpgradeNotesService } from "../../../services/Api/LevelService";
import { useTerminology } from "../../../services/TerminologyContext";
import { fireAndForget } from "../../../utils/fireAndForget";
import { COULD_NOT_SAVE } from "./couldNotSave";
import { needsItemTypesSentence } from "./needsItemTypesSentence";

const UPGRADE_NOTES = ["levels", "upgrade-notes"] as const;

const AFTER_THE_UPGRADE = "After the upgrade";

const COULD_NOT_LOAD_THE_NOTES = "Could not load the upgrade notes.";

// A unit's settings are where a type is ticked; the number of its level says which kind of page holds them.
const SETTINGS_PAGE_OF: Readonly<Record<UnitLevel, string>> = {
	[TEAM_LEVEL]: "teams",
	[PORTFOLIO_LEVEL]: "portfolios",
};

const settingsPathOf = (note: INeedsItemTypesNote): string =>
	`/${SETTINGS_PAGE_OF[note.level]}/${note.unitId}/settings`;

const NotesFrame: React.FC<
	Readonly<{ status: "ready" | "error"; children: React.ReactNode }>
> = ({ status, children }) => (
	<InputGroup title={AFTER_THE_UPGRADE} initiallyExpanded={true}>
		<Stack data-widget-status={status} spacing={1.5} sx={{ width: "100%" }}>
			{children}
		</Stack>
	</InputGroup>
);

const NeedsItemTypesLine: React.FC<{ note: INeedsItemTypesNote }> = ({
	note,
}) => {
	const { getTerm } = useTerminology();
	return (
		<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
			<Typography variant="body2">
				{needsItemTypesSentence(note, getTerm(TERMINOLOGY_KEYS.WORK_ITEM))}
			</Typography>
			<Button size="small" component={RouterLink} to={settingsPathOf(note)}>
				Open settings
			</Button>
		</Box>
	);
};

type Dismissal = "idle" | "saving" | "failed" | "done";

const TypeOnBothLevelsLine: React.FC<{
	note: ITypeOnBothLevelsNote;
	notesService: IUpgradeNotesService;
	onDismissed: () => void;
}> = ({ note, notesService, onDismissed }) => {
	const { getTerm } = useTerminology();
	const [dismissal, setDismissal] = useState<Dismissal>("idle");

	const dismiss = async () => {
		setDismissal("saving");
		try {
			await notesService.dismissTypeOnBothLevels(note.connectionId, note.type);
			setDismissal("done");
			onDismissed();
		} catch {
			setDismissal("failed");
		}
	};

	// A done dismissal hides the line at once; the notes asked again then leave it out for good.
	if (dismissal === "done") {
		return null;
	}

	return (
		<Box>
			<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
				<Typography variant="body2">
					{`On ${note.connectionName}, ${note.type} is a ${getTerm(TERMINOLOGY_KEYS.WORK_ITEM)} type and a ${getTerm(TERMINOLOGY_KEYS.FEATURE)} type. ${getTerm(TERMINOLOGY_KEYS.TEAMS)} and ${getTerm(TERMINOLOGY_KEYS.PORTFOLIOS)} read it as before. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker.`}
				</Typography>
				<Button
					size="small"
					disabled={dismissal === "saving"}
					onClick={() => fireAndForget(dismiss())}
				>
					Dismiss
				</Button>
			</Box>
			{dismissal === "failed" && (
				<Typography variant="body2" color="error">
					{COULD_NOT_SAVE}
				</Typography>
			)}
		</Box>
	);
};

const MovedItemLine: React.FC<{ note: IMovedItemNote }> = ({ note }) => {
	const { getTerm } = useTerminology();
	const left =
		note.leftDeliveries.length === 0
			? ""
			: ` It left ${note.leftDeliveries.join(", ")}.`;
	return (
		<Typography variant="body2">
			{`${note.referenceId} ${note.itemName} belongs to ${note.holderName} now: ${getTerm(TERMINOLOGY_KEYS.PORTFOLIOS)} that read the same ${getTerm(TERMINOLOGY_KEYS.FEATURE)} keep it with the lower number, so ${note.lostByName} lost it.${left}`}
		</Typography>
	);
};

const CouldNotLoadTheNotes: React.FC<{ onTryAgain: () => void }> = ({
	onTryAgain,
}) => (
	<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
		<WarningAmberIcon color="warning" fontSize="small" />
		<Typography variant="body2" color="text.secondary">
			{COULD_NOT_LOAD_THE_NOTES}
		</Typography>
		<Button size="small" onClick={onTryAgain}>
			Try again
		</Button>
	</Box>
);

// Asked only once the permissions say a System Admin is looking, so nobody else ever asks for the notes.
const UpgradeNotesOfASystemAdmin: React.FC<{
	notesService: IUpgradeNotesService;
}> = ({ notesService }) => {
	const notes = usePageFreshQuery(UPGRADE_NOTES, () =>
		notesService.getUpgradeNotes(),
	);

	if (notes.isFailed) {
		return (
			<NotesFrame status="error">
				<CouldNotLoadTheNotes onTryAgain={notes.askAgain} />
			</NotesFrame>
		);
	}

	const answer = notes.answer;
	if (
		answer === undefined ||
		(answer.needsItemTypes.length === 0 &&
			answer.typesOnBothLevels.length === 0 &&
			answer.movedItems.length === 0)
	) {
		return null;
	}

	return (
		<NotesFrame status="ready">
			{answer.needsItemTypes.map((note) => (
				<NeedsItemTypesLine key={`${note.level}-${note.unitId}`} note={note} />
			))}
			{answer.typesOnBothLevels.map((note) => (
				<TypeOnBothLevelsLine
					key={`${note.connectionId}-${note.type}`}
					note={note}
					notesService={notesService}
					onDismissed={notes.askAgain}
				/>
			))}
			{answer.movedItems.map((note) => (
				<MovedItemLine
					key={`${note.referenceId}-${note.lostByName}`}
					note={note}
				/>
			))}
		</NotesFrame>
	);
};

/**
 * What the upgrade left for a System Admin to act on or know: units that read no types, types a connection lists
 * on both levels, and items it gave to another upper unit. Nobody else sees it, and it never shows empty.
 */
const UpgradeNotesBox: React.FC = () => {
	const rbac = useRbac();
	const { levelService } = useContext(ApiServiceContext);
	if (rbac.isLoading || rbac.loadFailed || !rbac.isSystemAdmin) {
		return null;
	}

	return <UpgradeNotesOfASystemAdmin notesService={levelService} />;
};

export default UpgradeNotesBox;
