import {
	Alert,
	Box,
	Button,
	CircularProgress,
	Typography,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import type React from "react";
import { useContext, useEffect, useState } from "react";
import { useLevels } from "../../../hooks/useLevels";
import { useWords } from "../../../hooks/useWords";
import { UNNAMED_UNIT_WORDS } from "../../../models/Levels/wordsOfLevel";
import type { IProposedLevel } from "../../../models/Mapping/ProposedLevel";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { fireAndForget } from "../../../utils/fireAndForget";
import AddItemTypeDialog from "../ConnectionMapping/AddItemTypeDialog";
import LevelRow from "../ConnectionMapping/LevelRow";

const COULD_NOT_READ_COPY = "Could not read the levels. Try again.";

interface ItemTypesPerLevelStepProps {
	/** The tracker as the proposals route names it, such as AzureDevOps. */
	readonly tracker: string;
	/** The tracker as the admin knows it, such as Azure DevOps. */
	readonly trackerName: string;
	/** The lists the admin keeps or changes; null until the proposal of the tracker has been read. */
	readonly chosen: IProposedLevel[] | null;
	readonly onChosenChange: (chosen: IProposedLevel[]) => void;
	/** True once the rows are shown, so the wizard enables Next only over what the admin can see. */
	readonly onReadyChange: (ready: boolean) => void;
}

const sameType = (a: string, b: string) => a.toLowerCase() === b.toLowerCase();

/** The wizard step that proposes the tracker's item types level by level, to keep or change before the connection is saved. */
const ItemTypesPerLevelStep: React.FC<ItemTypesPerLevelStepProps> = ({
	tracker,
	trackerName,
	chosen,
	onChosenChange,
	onReadyChange,
}) => {
	const { connectionMappingService } = useContext(ApiServiceContext);
	const levels = useLevels();
	const { unit } = useWords();
	const wordsOf = (level: number) => unit(level) ?? UNNAMED_UNIT_WORDS;
	const [adding, setAdding] = useState<number | null>(null);
	const proposals = useQuery({
		queryKey: ["connection-mapping-proposals", tracker],
		queryFn: () => connectionMappingService.getProposals(tracker),
		gcTime: 0,
		retry: false,
	});

	useEffect(() => {
		if (chosen === null && proposals.data) {
			onChosenChange(proposals.data);
		}
	}, [chosen, proposals.data, onChosenChange]);

	const failed = proposals.isError || levels.isFailed;
	const ready = chosen !== null && levels.answer !== undefined && !failed;
	useEffect(() => {
		onReadyChange(ready);
	}, [ready, onReadyChange]);

	const tryAgain = () => {
		if (proposals.isError) {
			fireAndForget(proposals.refetch());
		}
		if (levels.isFailed) {
			levels.askAgain();
		}
	};

	const change = (level: number, types: string[]) =>
		onChosenChange(
			(chosen ?? []).map((each) =>
				each.level === level ? { ...each, types } : each,
			),
		);

	let body: React.ReactNode;
	if (failed) {
		body = (
			<Alert
				severity="error"
				action={
					<Button color="inherit" size="small" onClick={tryAgain}>
						Try again
					</Button>
				}
			>
				{COULD_NOT_READ_COPY}
			</Alert>
		);
	} else if (ready) {
		body = (
			<Box>
				<Typography variant="subtitle1">Item types per level</Typography>
				<Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
					{`(proposed for ${trackerName}; change them now or later on Connection mapping)`}
				</Typography>
				{chosen.map((each) => (
					<LevelRow
						key={each.level}
						level={{
							level: each.level,
							unitCount: 0,
							types: each.types.map((name) => ({ name, onBothLevels: false })),
						}}
						words={wordsOf(each.level)}
						onAdd={() => setAdding(each.level)}
						onRemove={(type) =>
							change(
								each.level,
								each.types.filter((kept) => kept !== type),
							)
						}
					/>
				))}
			</Box>
		);
	} else {
		body = <CircularProgress />;
	}

	const addingTo = chosen?.find((each) => each.level === adding);

	return (
		<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
			{body}
			{addingTo && (
				<AddItemTypeDialog
					unitSingular={wordsOf(addingTo.level).unitSingular}
					unitPlural={wordsOf(addingTo.level).unitPlural}
					unitCount={0}
					listed={addingTo.types}
					onAdd={(type) => {
						if (!addingTo.types.some((kept) => sameType(kept, type))) {
							change(addingTo.level, [...addingTo.types, type]);
						}
						return Promise.resolve();
					}}
					onClose={() => setAdding(null)}
				/>
			)}
		</Box>
	);
};

export default ItemTypesPerLevelStep;
