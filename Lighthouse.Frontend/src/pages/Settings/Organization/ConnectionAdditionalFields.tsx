import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useState } from "react";
import UpdateQuestion, {
	type WhyUpdate,
} from "../../../components/Common/Connection/UpdateQuestion";
import {
	fieldsChangedSince,
	whyUpdate,
} from "../../../components/Common/Connection/whatASaveAsks";
import { useRefreshConfiguredConnections } from "../../../hooks/useConfiguredConnections";
import { useConnectionAdditionalFields } from "../../../hooks/useConnectionAdditionalFields";
import { UsageDataUpdates } from "../../../models/UsageData/UsageData";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import AdditionalFieldsEditor from "../Connections/AdditionalFieldsEditor";
import CouldNotLoad from "./CouldNotLoad";
import LoneSpinner from "./LoneSpinner";

const HEADING = "Additional fields (all levels)";
const COULD_NOT_LOAD_THE_FIELDS = "Could not load the additional fields.";
const CHANGED_MEANWHILE =
	"Someone changed this meanwhile. Check the list and save again.";
const OVER_THE_PLAN =
	"You've exceeded the number of additional fields allowed on your plan.";
// The server's own sentence names the field and who still uses it, so it is shown as it stands.
const FIELD_STILL_IN_USE_CODE = "additional-field-in-use";

const isStale = (error: unknown): boolean =>
	error instanceof ApiError &&
	error.code === 409 &&
	error.problemCode !== FIELD_STILL_IN_USE_CODE;

const refusalOf = (error: unknown): string => {
	if (isStale(error)) {
		return CHANGED_MEANWHILE;
	}
	if (error instanceof ApiError && error.code === 403) {
		return OVER_THE_PLAN;
	}
	return error instanceof Error ? error.message : String(error);
};

interface Asking {
	fields: IAdditionalFieldDefinition[];
	why: WhyUpdate;
	/** The version of the list the admin changed, so a save over someone else's later change is refused. */
	concurrencyToken: string;
	answered: (accepted: boolean) => void;
}

/** A connection's Additional Fields, each change saved on its own. */
const ConnectionAdditionalFields: React.FC<{
	connection: IWorkTrackingSystemConnection;
}> = ({ connection }) => {
	const connectionId = connection.id ?? 0;
	const read = useConnectionAdditionalFields(connectionId);
	const { workTrackingSystemService } = useContext(ApiServiceContext);
	const refreshConnections = useRefreshConfiguredConnections();
	const reportUsage = useUsageDataReporter();
	const [asking, setAsking] = useState<Asking | undefined>(undefined);
	// Cancel only hides the question, so it fades out; an answer takes it away at once.
	const [questionOpen, setQuestionOpen] = useState(false);
	const [saving, setSaving] = useState(false);
	const [refusal, setRefusal] = useState<string | undefined>(undefined);

	// Whether the change was stored, which is what decides if the dialog holding it may close.
	const send = async (
		fields: IAdditionalFieldDefinition[],
		concurrencyToken: string,
		startUpdates: boolean,
	): Promise<boolean> => {
		setSaving(true);
		try {
			await workTrackingSystemService.saveAdditionalFields(connectionId, {
				fields,
				concurrencyToken,
				startUpdates,
			});
			read.readAgain();
			refreshConnections();
			return true;
		} catch (error) {
			setRefusal(refusalOf(error));
			if (isStale(error)) {
				read.readAgain();
			}
			return false;
		} finally {
			setSaving(false);
		}
	};

	const change = (
		stored: { fields: IAdditionalFieldDefinition[]; concurrencyToken: string },
		fields: IAdditionalFieldDefinition[],
	): Promise<boolean> => {
		setRefusal(undefined);
		const why = whyUpdate(
			fieldsChangedSince(stored.fields, fields),
			connection.usedBy ?? { teams: 0, portfolios: 0 },
		);
		if (why === null) {
			return send(fields, stored.concurrencyToken, true);
		}
		return new Promise((answered) => {
			setAsking({
				fields,
				why,
				concurrencyToken: stored.concurrencyToken,
				answered,
			});
			setQuestionOpen(true);
		});
	};

	// The question is gone before the save is sent, and only a stored change that asked it is reported.
	const answer = (asked: Asking, startUpdates: boolean) => async () => {
		setAsking(undefined);
		const accepted = await send(
			asked.fields,
			asked.concurrencyToken,
			startUpdates,
		);
		if (accepted) {
			reportUsage({
				name: UsageDataEventName.WorkTrackingSystemFieldsChanged,
				updates: startUpdates ? UsageDataUpdates.Now : UsageDataUpdates.Later,
			});
		}
		asked.answered(accepted);
	};

	const content = () => {
		if (read.isError) {
			return (
				<CouldNotLoad
					message={COULD_NOT_LOAD_THE_FIELDS}
					onTryAgain={read.readAgain}
				/>
			);
		}
		const stored = read.data;
		if (stored === undefined) {
			return <LoneSpinner widgetKey="connection-additional-fields" />;
		}
		return (
			<>
				<AdditionalFieldsEditor
					title={HEADING}
					workTrackingSystemType={connection.workTrackingSystem}
					fields={stored.fields}
					onChange={(fields) => change(stored, fields)}
					busy={saving || read.isFetching}
					refusal={refusal}
					onDialogCancelled={() => setRefusal(undefined)}
				/>
				{asking && (
					<UpdateQuestion
						open={questionOpen}
						why={asking.why}
						onUpdate={answer(asking, true)}
						onSaveOnly={answer(asking, false)}
						onCancel={() => {
							setQuestionOpen(false);
							asking.answered(false);
						}}
					/>
				)}
			</>
		);
	};

	return (
		<Box component="section" aria-label={HEADING} sx={{ px: 2, pt: 2 }}>
			{/* The list carries the heading itself, beside its button. */}
			{(read.isError || read.data === undefined) && (
				<Typography variant="subtitle2" color="text.secondary" component="h3">
					{HEADING}
				</Typography>
			)}
			{content()}
		</Box>
	);
};

export default ConnectionAdditionalFields;
