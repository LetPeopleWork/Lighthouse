import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useState } from "react";
import AddItemTypeDialog from "../../../components/Common/ConnectionMapping/AddItemTypeDialog";
import { COULD_NOT_LOAD_THE_MAPPING } from "../../../components/Common/ConnectionMapping/connectionMappingWords";
import CouldNotLoad from "../../../components/Common/CouldNotLoad/CouldNotLoad";
import { useConnectionAdditionalFields } from "../../../hooks/useConnectionAdditionalFields";
import { useConnectionMapping } from "../../../hooks/useConnectionMapping";
import { useReadWriteBackAgain } from "../../../hooks/useConnectionWriteBackMappings";
import { useLevelWords } from "../../../hooks/useLevelWords";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { WriteBackAppliesTo } from "../../../models/WorkTracking/WriteBackMappingDefinition";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import ConnectionMappingLevels from "./ConnectionMappingLevels";
import ConnectionWriteBack from "./ConnectionWriteBack";
import CopyMappingDialog from "./CopyMappingDialog";
import LoneSpinner from "./LoneSpinner";
import RemoveItemTypeDialog from "./RemoveItemTypeDialog";

type Editing =
	| { kind: "adding"; level: IMappedLevel }
	| { kind: "removing"; level: IMappedLevel; type: string }
	| { kind: "copying" };

/** One connection's mapping: its level rows, and the add and remove dialogs a System Admin edits it with. */
const ConnectionMappingPanel: React.FC<{
	connection: IWorkTrackingSystemConnection;
	/** The other connections of the same tracker kind, which a mapping can be copied from. */
	sources: IWorkTrackingSystemConnection[];
}> = ({ connection, sources }) => {
	const connectionId = connection.id ?? 0;
	const mapping = useConnectionMapping(connectionId);
	const additionalFields = useConnectionAdditionalFields(connectionId);
	const readWriteBackAgain = useReadWriteBackAgain(connectionId);
	const { connectionMappingService } = useContext(ApiServiceContext);
	const wordsOf = useLevelWords();
	const [editing, setEditing] = useState<Editing | undefined>(undefined);

	if (mapping.isFailed) {
		return (
			<CouldNotLoad
				message={COULD_NOT_LOAD_THE_MAPPING}
				onTryAgain={mapping.askAgain}
			/>
		);
	}
	const read = mapping.answer;
	if (read === undefined) {
		return <LoneSpinner />;
	}
	if (!read.usesItemTypes) {
		return (
			<Typography variant="body2" sx={{ p: 2 }}>
				{`${connection.workTrackingSystem} does not use types; nothing to map.`}
			</Typography>
		);
	}

	// Every write, done or refused, reads the mapping again, so the next one is decided on what is stored now. It can
	// move the connection's version too, which the write-back blocks name.
	const written = async (write: Promise<void>) => {
		try {
			await write;
		} finally {
			mapping.askAgain();
			readWriteBackAgain();
		}
	};
	const stopEditing = () => setEditing(undefined);

	return (
		<Box sx={{ p: 2 }}>
			<ConnectionMappingLevels
				mapping={read}
				wordsOf={wordsOf}
				onAdd={(level) => setEditing({ kind: "adding", level })}
				onRemove={(level, type) =>
					setEditing({ kind: "removing", level, type })
				}
				onCopy={
					sources.length > 0 ? () => setEditing({ kind: "copying" }) : undefined
				}
				defaults={{
					fields:
						additionalFields.data?.fields ??
						connection.additionalFieldDefinitions ??
						[],
					tracker: connection.workTrackingSystem,
					// A level default can take a field into use, which changes the version a field save names.
					onSaved: () => {
						mapping.askAgain();
						additionalFields.readAgain();
						readWriteBackAgain();
					},
				}}
				renderWriteBack={(scope) => (
					<ConnectionWriteBack
						connection={connection}
						appliesTo={WriteBackAppliesTo[scope]}
						fields={additionalFields}
					/>
				)}
			/>
			{editing?.kind === "copying" && (
				<CopyMappingDialog
					open
					target={connection}
					sources={sources}
					onClose={stopEditing}
					onCopied={() => {
						mapping.askAgain();
						readWriteBackAgain();
						stopEditing();
					}}
				/>
			)}
			{editing?.kind === "adding" && (
				<AddItemTypeDialog
					{...wordsOf(editing.level.level)}
					unitCount={editing.level.unitCount}
					listed={editing.level.types.map((type) => type.name)}
					onAdd={(type) =>
						written(
							connectionMappingService.addType(
								connectionId,
								editing.level.level,
								type,
								read.version,
							),
						)
					}
					onClose={stopEditing}
				/>
			)}
			{editing?.kind === "removing" && (
				<RemoveItemTypeDialog
					{...wordsOf(editing.level.level)}
					connectionId={connectionId}
					level={editing.level.level}
					type={editing.type}
					onRemove={(confirmedUnits) =>
						written(
							connectionMappingService.removeType(
								connectionId,
								editing.level.level,
								editing.type,
								read.version,
								confirmedUnits,
							),
						)
					}
					onClose={stopEditing}
				/>
			)}
		</Box>
	);
};

export default ConnectionMappingPanel;
