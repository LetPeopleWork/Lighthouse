import {
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogContentText,
	DialogTitle,
} from "@mui/material";
import type React from "react";
import { useId } from "react";
import { useWords } from "../../../hooks/useWords";
import type { CountedUnits } from "../../../models/Levels/wordsOfLevel";
import type { IUnitsOnLevel } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import ActionButton from "../ActionButton/ActionButton";

/** What a changed default's followers read differently once they have been updated. */
export type WhatChanges = "parents" | "dependencies" | "sizes" | "owners";

/** Why the save asks before it updates anyone, in the words of those it would update. */
export type WhyUpdate =
	| { because: "fields"; perLevel: readonly IUnitsOnLevel[] }
	| {
			because: "defaults";
			/** The plural of the units on the level that holds the default, and of their items. */
			units: string;
			items: string;
			setting: string;
			change: WhatChanges;
	  }
	| { because: "estimation"; units: string };

const possessiveOfPlural = (plural: string): string =>
	plural.endsWith("s") ? `${plural}'` : `${plural}'s`;

const whenTheyChange = (change: WhatChanges, items: string): string => {
	const theirs = possessiveOfPlural(items);
	const sentences: Record<WhatChanges, string> = {
		parents: "Their parents change only once they have been updated.",
		dependencies: "Their dependencies change only once they have been updated.",
		sizes: `Their ${theirs} sizes change only once they have been updated.`,
		owners: `Their ${theirs} owners change only once they have been updated.`,
	};
	return sentences[change];
};

const whatTheQuestionSays = (
	why: WhyUpdate,
	counted: CountedUnits | undefined,
): string => {
	if (why.because === "fields") {
		const everyone =
			counted === undefined ? "everything" : `each ${counted.singulars}`;
		return `You changed the Additional Fields. Their values only fill in once ${everyone} on this connection has been updated. Save only: they fill in with the next scheduled update instead.`;
	}
	if (why.because === "estimation") {
		return `The ${why.units} that follow it show the new estimation the next time their pages load.`;
	}
	return `This updates the ${why.units} that follow the ${why.setting} default. ${whenTheyChange(why.change, why.items)} Save only: they change at their next scheduled update.`;
};

const titleOf = (why: WhyUpdate, counted: CountedUnits | undefined): string => {
	if (why.because === "estimation") {
		return "Change the Estimation default?";
	}
	if (why.because === "defaults") {
		return `Update the ${why.units} that follow this default?`;
	}
	return `Update ${counted?.counts ?? "all"}?`;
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
	const { countedUnits } = useWords();
	const counted =
		why.because === "fields" ? countedUnits(why.perLevel) : undefined;

	// An Estimation default is read when a page loads, so there is no update to offer, only the save.
	const asksToUpdate = why.because !== "estimation";

	return (
		<Dialog
			open={open}
			onClose={onCancel}
			aria-labelledby={titleId}
			aria-describedby={descriptionId}
		>
			<DialogTitle id={titleId}>{titleOf(why, counted)}</DialogTitle>
			<DialogContent>
				<DialogContentText id={descriptionId}>
					{whatTheQuestionSays(why, counted)}
				</DialogContentText>
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel} color="primary">
					Cancel
				</Button>
				{asksToUpdate && (
					<ActionButton
						buttonText="Save only"
						onClickHandler={onSaveOnly}
						buttonVariant="text"
					/>
				)}
				<ActionButton
					buttonText={asksToUpdate ? "Save and update" : "Save"}
					onClickHandler={onUpdate}
					buttonVariant="text"
					autoFocus
				/>
			</DialogActions>
		</Dialog>
	);
};

export default UpdateQuestion;
