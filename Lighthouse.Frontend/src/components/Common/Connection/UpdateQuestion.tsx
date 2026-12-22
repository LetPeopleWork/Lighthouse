import {
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogContentText,
	DialogTitle,
} from "@mui/material";
import type React from "react";
import { useId, useState } from "react";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import ActionButton from "../ActionButton/ActionButton";

/** What a changed default's followers read differently once they have been updated. */
export type WhatChanges = "parents" | "dependencies" | "sizes" | "owners";

/** Why the save asks before it updates anyone, and how many it would update. */
export type WhyUpdate =
	| { because: "fields"; teams: number; portfolios: number }
	| {
			because: "defaults";
			teams: number;
			portfolios: number;
			setting: string;
			change: WhatChanges;
	  }
	| {
			because: "estimation";
			teams: number;
			portfolios: number;
	  };

const counted = (count: number, singular: string, plural: string): string =>
	`${count} ${count === 1 ? singular : plural}`;

interface Words {
	team: string;
	teams: string;
	portfolio: string;
	portfolios: string;
	features: string;
}

const possessiveOfPlural = (plural: string): string =>
	plural.endsWith("s") ? `${plural}'` : `${plural}'s`;

const whenTheyChange = (change: WhatChanges, words: Words): string => {
	const features = possessiveOfPlural(words.features);
	const sentences: Record<WhatChanges, string> = {
		parents: "Their parents change only once they have been updated.",
		dependencies: "Their dependencies change only once they have been updated.",
		sizes: `Their ${features} sizes change only once they have been updated.`,
		owners: `Their ${features} owners change only once they have been updated.`,
	};
	return sentences[change];
};

// A default is held by one level, so those following it are Teams or Portfolios, never both.
const followersOf = (why: WhyUpdate, words: Words): string => {
	if (why.teams > 0) {
		return counted(why.teams, words.team, words.teams);
	}
	return why.portfolios > 0
		? counted(why.portfolios, words.portfolio, words.portfolios)
		: "";
};

const whatTheQuestionSays = (why: WhyUpdate, words: Words): string => {
	if (why.because === "fields") {
		return `You changed the Additional Fields. Their values only fill in once each ${words.team} and ${words.portfolio} on this connection has been updated. Save only: they fill in with the next scheduled update instead.`;
	}
	const verb = why.teams + why.portfolios === 1 ? "follows" : "follow";
	if (why.because === "estimation") {
		return `${followersOf(why, words)} ${verb} it; they show the new estimation the next time their pages load.`;
	}
	return `${followersOf(why, words)} ${verb} the ${why.setting} default. ${whenTheyChange(why.change, words)} Save only: they change at their next scheduled update.`;
};

const titleOf = (why: WhyUpdate, words: Words): string => {
	if (why.because === "estimation") {
		return "Change the Estimation default?";
	}
	return `Update ${counted(why.teams, words.team, words.teams)} and ${counted(why.portfolios, words.portfolio, words.portfolios)}?`;
};

interface UpdateQuestionProps {
	open: boolean;
	why: WhyUpdate;
	onUpdate: () => Promise<void>;
	onSaveOnly: () => Promise<void>;
	onCancel: () => void;
}

const UpdateQuestion: React.FC<UpdateQuestionProps> = ({
	open,
	why,
	onUpdate,
	onSaveOnly,
	onCancel,
}) => {
	const titleId = useId();
	const descriptionId = useId();
	const [saving, setSaving] = useState(false);
	const { getTerm } = useTerminology();
	const words: Words = {
		team: getTerm(TERMINOLOGY_KEYS.TEAM),
		teams: getTerm(TERMINOLOGY_KEYS.TEAMS),
		portfolio: getTerm(TERMINOLOGY_KEYS.PORTFOLIO),
		portfolios: getTerm(TERMINOLOGY_KEYS.PORTFOLIOS),
		features: getTerm(TERMINOLOGY_KEYS.FEATURES),
	};

	// An Estimation default is read when a page loads, so there is no update to offer, only the save.
	const asksToUpdate = why.because !== "estimation";

	const whileSaving = (answer: () => Promise<void>) => async () => {
		setSaving(true);
		try {
			await answer();
		} finally {
			setSaving(false);
		}
	};

	return (
		<Dialog
			open={open}
			onClose={saving ? undefined : onCancel}
			aria-labelledby={titleId}
			aria-describedby={descriptionId}
		>
			<DialogTitle id={titleId}>{titleOf(why, words)}</DialogTitle>
			<DialogContent>
				<DialogContentText id={descriptionId}>
					{whatTheQuestionSays(why, words)}
				</DialogContentText>
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel} color="primary" disabled={saving}>
					Cancel
				</Button>
				{asksToUpdate && (
					<ActionButton
						buttonText="Save only"
						onClickHandler={whileSaving(onSaveOnly)}
						buttonVariant="text"
						disabled={saving}
					/>
				)}
				<ActionButton
					buttonText={asksToUpdate ? "Save and update" : "Save"}
					onClickHandler={whileSaving(onUpdate)}
					buttonVariant="text"
					disabled={saving}
					autoFocus
				/>
			</DialogActions>
		</Dialog>
	);
};

export default UpdateQuestion;
