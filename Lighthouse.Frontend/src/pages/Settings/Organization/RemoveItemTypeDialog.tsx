import Alert from "@mui/material/Alert";
import Button from "@mui/material/Button";
import CircularProgress from "@mui/material/CircularProgress";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogContentText from "@mui/material/DialogContentText";
import DialogTitle from "@mui/material/DialogTitle";
import { useQuery } from "@tanstack/react-query";
import type React from "react";
import { useContext, useId, useState } from "react";
import { tickItAgainLine } from "../../../components/Common/ConnectionMapping/connectionMappingWords";
import { COULD_NOT_SAVE } from "../../../components/Common/ConnectionMapping/couldNotSave";
import CouldNotLoad from "../../../components/Common/CouldNotLoad/CouldNotLoad";
import type {
	IUnitKey,
	IUnitReading,
} from "../../../models/Mapping/ConnectionMapping";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { fireAndForget } from "../../../utils/fireAndForget";

interface RemoveItemTypeDialogProps {
	readonly connectionId: number;
	readonly level: number;
	readonly type: string;
	readonly unitSingular: string;
	readonly unitPlural: string;
	/** Removes the type for exactly the units the admin was shown. */
	readonly onRemove: (confirmedUnits: IUnitKey[]) => Promise<void>;
	readonly onClose: () => void;
}

const Readers: React.FC<{
	readers: readonly IUnitReading[];
	unitPlural: string;
}> = ({ readers, unitPlural }) =>
	readers.length === 0 ? (
		<DialogContentText>{`No ${unitPlural} read it.`}</DialogContentText>
	) : (
		<>
			<DialogContentText>{`These ${unitPlural} stop reading it:`}</DialogContentText>
			<ul>
				{readers.map((reader) => (
					<li key={`${reader.level}-${reader.id}`}>{reader.name}</li>
				))}
			</ul>
		</>
	);

/** Names the units that stop reading a type before it is removed; a failed removal keeps it open and reads them again. */
const RemoveItemTypeDialog: React.FC<RemoveItemTypeDialogProps> = ({
	connectionId,
	level,
	type,
	unitSingular,
	unitPlural,
	onRemove,
	onClose,
}) => {
	const titleId = useId();
	const { connectionMappingApi } = useContext(ApiServiceContext);
	const readers = useQuery({
		queryKey: ["connection-mapping-readers", connectionId, level, type],
		queryFn: () => connectionMappingApi.getReaders(connectionId, level, type),
		gcTime: 0,
	});
	// A list that could not be read again is not shown: it may no longer name the units that stop reading the type.
	const shownReaders = readers.isError ? undefined : readers.data;
	const [removing, setRemoving] = useState(false);
	const [failed, setFailed] = useState(false);

	const remove = async (shown: readonly IUnitReading[]) => {
		setRemoving(true);
		setFailed(false);
		try {
			await onRemove(
				shown.map(({ level: unitLevel, id }) => ({ level: unitLevel, id })),
			);
			onClose();
		} catch {
			setFailed(true);
			fireAndForget(readers.refetch());
		} finally {
			setRemoving(false);
		}
	};

	return (
		<Dialog open onClose={onClose} aria-labelledby={titleId}>
			<DialogTitle
				id={titleId}
			>{`Remove ${type} from the ${unitSingular} level?`}</DialogTitle>
			<DialogContent>
				{readers.isPending && <CircularProgress size={20} />}
				{readers.isError && (
					<CouldNotLoad
						message={`The ${unitPlural} that read it couldn't be loaded.`}
						buttonText="Retry"
						onTryAgain={() => fireAndForget(readers.refetch())}
					/>
				)}
				{shownReaders && (
					<Readers readers={shownReaders} unitPlural={unitPlural} />
				)}
				<DialogContentText>{tickItAgainLine(unitPlural)}</DialogContentText>
				{failed && (
					<Alert severity="error" sx={{ mt: 2 }}>
						{COULD_NOT_SAVE}
					</Alert>
				)}
			</DialogContent>
			<DialogActions>
				<Button onClick={onClose}>Cancel</Button>
				<Button
					variant="contained"
					color="error"
					onClick={() => shownReaders && fireAndForget(remove(shownReaders))}
					disabled={removing || shownReaders === undefined}
				>
					Remove
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default RemoveItemTypeDialog;
