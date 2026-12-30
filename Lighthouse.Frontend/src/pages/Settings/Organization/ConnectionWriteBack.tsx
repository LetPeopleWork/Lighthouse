import Box from "@mui/material/Box";
import type React from "react";
import { useState } from "react";
import WriteConsentAlert from "../../../components/Common/Connections/WriteConsentAlert";
import CouldNotLoad from "../../../components/Common/CouldNotLoad/CouldNotLoad";
import { useRefreshConfiguredConnections } from "../../../hooks/useConfiguredConnections";
import type { useConnectionAdditionalFields } from "../../../hooks/useConnectionAdditionalFields";
import { useConnectionWriteBackMappings } from "../../../hooks/useConnectionWriteBackMappings";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IWriteBackMappingDefinition,
	takesWriteBack,
	type WriteBackAppliesTo,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";
import WriteBackMappingsEditor from "../Connections/WriteBackMappingsEditor";
import LevelSectionLabel from "./LevelSectionLabel";
import LoneSpinner from "./LoneSpinner";
import { isStale, refusalOfASave } from "./savedOnItsOwn";

const COULD_NOT_LOAD_THE_MAPPINGS = "Could not load the write-back mappings";
const NOT_ON_THIS_PLAN =
	"Write-back mappings are not available on your current plan.";

interface ConnectionWriteBackProps {
	connection: IWorkTrackingSystemConnection;
	appliesTo: WriteBackAppliesTo;
	/** The tab's own read of the fields a mapping can write into. */
	fields: ReturnType<typeof useConnectionAdditionalFields>;
}

const WriteBackBlock: React.FC<ConnectionWriteBackProps> = ({
	connection,
	appliesTo,
	fields,
}) => {
	const connectionId = connection.id ?? 0;
	const read = useConnectionWriteBackMappings(connectionId);
	const refreshConnections = useRefreshConfiguredConnections();
	const [refusal, setRefusal] = useState<string | undefined>(undefined);

	// The list and the version both come from what is on screen when the change is made.
	const change = async (
		concurrencyToken: string,
		mappings: IWriteBackMappingDefinition[],
	): Promise<boolean> => {
		setRefusal(undefined);
		try {
			await read.save({
				appliesTo,
				save: { mappings, concurrencyToken },
			});
			fields.readAgain();
			refreshConnections();
			return true;
		} catch (error) {
			setRefusal(refusalOfASave(error, NOT_ON_THIS_PLAN));
			if (isStale(error)) {
				read.readAgain();
			}
			return false;
		}
	};

	const content = () => {
		if (read.isError || fields.isError) {
			return (
				<CouldNotLoad
					message={COULD_NOT_LOAD_THE_MAPPINGS}
					onTryAgain={() => {
						read.readAgain();
						fields.readAgain();
					}}
				/>
			);
		}
		const stored = read.data;
		if (stored === undefined || fields.data === undefined) {
			return <LoneSpinner widgetKey={`connection-write-back-${appliesTo}`} />;
		}
		const mappings = stored.mappings.filter(
			(mapping) => mapping.appliesTo === appliesTo,
		);
		return (
			<>
				{mappings.length > 0 && (
					<WriteConsentAlert
						connection={connection}
						onSignedIn={refreshConnections}
					/>
				)}
				<WriteBackMappingsEditor
					appliesTo={appliesTo}
					mappings={mappings}
					additionalFields={fields.data.fields.filter(
						(field) => !field.isPredefined,
					)}
					workTrackingSystemType={connection.workTrackingSystem}
					onChange={(wanted) => change(stored.concurrencyToken, wanted)}
					busy={read.isSaving || read.isFetching}
					refusal={refusal}
					onDialogCancelled={() => setRefusal(undefined)}
				/>
			</>
		);
	};

	return (
		<Box>
			<LevelSectionLabel>Write-back</LevelSectionLabel>
			{content()}
		</Box>
	);
};

/** What one level of a connection writes back, inside that level's box, each change saved on its own. */
const ConnectionWriteBack: React.FC<ConnectionWriteBackProps> = (props) => {
	const { connection, appliesTo } = props;
	// The API stores a mapping on any tracker, so one that cannot take write-back still has to let it be removed.
	const shown =
		takesWriteBack(connection.workTrackingSystem) ||
		connection.writeBackMappingDefinitions?.some(
			(mapping) => mapping.appliesTo === appliesTo,
		);
	return shown ? <WriteBackBlock {...props} /> : null;
};

export default ConnectionWriteBack;
