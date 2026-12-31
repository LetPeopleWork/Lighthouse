import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import CircularProgress from "@mui/material/CircularProgress";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogTitle from "@mui/material/DialogTitle";
import MenuItem from "@mui/material/MenuItem";
import TextField from "@mui/material/TextField";
import Typography from "@mui/material/Typography";
import { useQuery } from "@tanstack/react-query";
import type React from "react";
import { useContext, useId, useState } from "react";
import { typeOnBothLevelsLine } from "../../../components/Common/ConnectionMapping/connectionMappingWords";
import { useLevels } from "../../../hooks/useLevels";
import { useWords } from "../../../hooks/useWords";
import type { LevelWords } from "../../../models/Levels/LevelWords";
import type { IMappingCopyPreview } from "../../../models/Mapping/MappingCopyPreview";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { MappedConnection } from "../../../modules/connections";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../services/TerminologyContext";
import { fireAndForget } from "../../../utils/fireAndForget";
import { typesOnBothLevels } from "./ConnectionMappingLevels";
import { needsItemTypesSentence } from "./needsItemTypesSentence";

interface CopyMappingDialogProps {
	open: boolean;
	target: MappedConnection;
	/** The other connections of the same tracker kind as the target. */
	sources: MappedConnection[];
	onClose: () => void;
	onCopied: () => void;
}

export const COULD_NOT_COPY = "Could not copy. Try again.";
export const ALREADY_THE_SAME = "The mapping is already the same.";

const Preview: React.FC<{
	preview: IMappingCopyPreview;
	wordsOf: (level: number) => LevelWords;
	workItem: string;
}> = ({ preview, wordsOf, workItem }) => {
	const levelLine = (level: number) => `${wordsOf(level).unitSingular} level`;
	const removedType = (removed: { level: number; type: string }) =>
		`${removed.type} (${levelLine(removed.level)})`;
	const unitSingulars = preview.levels.map(
		(level) => wordsOf(level.level).unitSingular,
	);
	return (
		<Box>
			{preview.levels.map((level) => (
				<Typography key={level.level} variant="body2">
					{`${levelLine(level.level)}: ${level.types.map((type) => type.name).join(", ")}`}
				</Typography>
			))}
			{preview.removed.length > 0 && (
				<Typography variant="body2" sx={{ mt: 1 }}>
					{`Removed: ${preview.removed.map(removedType).join(", ")}`}
				</Typography>
			)}
			{preview.stopReading.map((unit) => (
				<Typography key={`${unit.level}-${unit.id}`} variant="body2">
					{`${unit.name} stops reading ${unit.types.join(", ")}.`}
				</Typography>
			))}
			{preview.leftWithNone.map((unit) => (
				<Typography key={`${unit.level}-${unit.id}`} variant="body2">
					{needsItemTypesSentence(
						{ unitName: unit.name, connectionName: null },
						workItem,
					)}
				</Typography>
			))}
			{typesOnBothLevels(preview).map((type) => (
				<Typography key={type} variant="body2" color="text.secondary">
					{typeOnBothLevelsLine(type, unitSingulars)}
				</Typography>
			))}
			{preview.alreadyTheSame && (
				<Typography variant="body2" sx={{ mt: 1 }}>
					{ALREADY_THE_SAME}
				</Typography>
			)}
		</Box>
	);
};

/** Shows what copying another connection's mapping onto the target would change, and copies it once the admin agrees. */
const CopyMappingDialog: React.FC<CopyMappingDialogProps> = ({
	open,
	target,
	sources,
	onClose,
	onCopied,
}) => {
	const titleId = useId();
	const { connectionMappingService } = useContext(ApiServiceContext);
	const { getTerm } = useTerminology();
	const { unit, rightAboveUnit } = useWords();
	const wordsOf = (level: number) => unit(level) ?? rightAboveUnit;
	const levels = useLevels();
	const targetId = target.id ?? 0;
	const [sourceId, setSourceId] = useState(sources[0]?.id ?? 0);
	const [copying, setCopying] = useState(false);
	const [copyFailed, setCopyFailed] = useState(false);

	const preview = useQuery({
		queryKey: ["connection-mapping-copy-preview", targetId, sourceId],
		queryFn: () => connectionMappingService.getCopyPreview(targetId, sourceId),
		enabled: open,
		gcTime: 0,
	});
	// The words of the levels are known before the result shows, so it never flashes the stored keys.
	const shown = levels.isLoading ? undefined : preview.data;

	const copy = async (previewed: IMappingCopyPreview) => {
		setCopying(true);
		setCopyFailed(false);
		try {
			await connectionMappingService.copyMapping(
				targetId,
				sourceId,
				previewed.targetVersion,
				previewed.sourceVersion,
				previewed.stopReading.map(({ level, id }) => ({ level, id })),
			);
			onCopied();
		} catch {
			// The refusal may mean a mapping moved, so the next try is decided on what is stored now.
			setCopyFailed(true);
			fireAndForget(preview.refetch());
		} finally {
			setCopying(false);
		}
	};

	return (
		<Dialog open={open} onClose={onClose} aria-labelledby={titleId}>
			<DialogTitle id={titleId}>{`Copy mapping to ${target.name}`}</DialogTitle>
			<DialogContent>
				<TextField
					select
					fullWidth
					margin="dense"
					label="From"
					value={sourceId}
					onChange={(event) => {
						setSourceId(Number(event.target.value));
						setCopyFailed(false);
					}}
				>
					{sources.map((source) => (
						<MenuItem key={source.id} value={source.id ?? 0}>
							{source.name}
						</MenuItem>
					))}
				</TextField>
				{(preview.isPending || levels.isLoading) && (
					<CircularProgress size={20} sx={{ mt: 2 }} />
				)}
				{preview.isError && (
					<Alert severity="error" sx={{ mt: 2 }}>
						{COULD_NOT_COPY}
					</Alert>
				)}
				{shown !== undefined && (
					<Box sx={{ mt: 2 }}>
						<Preview
							preview={shown}
							wordsOf={wordsOf}
							workItem={getTerm(TERMINOLOGY_KEYS.WORK_ITEM)}
						/>
					</Box>
				)}
				{copyFailed && (
					<Alert severity="error" sx={{ mt: 2 }}>
						{COULD_NOT_COPY}
					</Alert>
				)}
			</DialogContent>
			<DialogActions>
				<Button onClick={onClose}>Cancel</Button>
				<Button
					variant="contained"
					onClick={() => shown && fireAndForget(copy(shown))}
					disabled={
						copying ||
						preview.isFetching ||
						shown === undefined ||
						shown.alreadyTheSame
					}
				>
					Copy mapping
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default CopyMappingDialog;
