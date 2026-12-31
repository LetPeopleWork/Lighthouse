import { graphql } from "../../../generated";
import type {
	IConnectionAdditionalFields,
	ISaveAdditionalFields,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { refusedSave } from "../changes/refusedSave";

const additionalFieldsQuery = graphql(`
	query AdditionalFieldsOfConnection($id: Int!) {
		connection(id: $id) {
			id
			version
			additionalFields {
				id
				displayName
				reference
				isPredefined
			}
		}
	}
`);

const saveAdditionalFieldsMutation = graphql(`
	mutation SaveAdditionalFields(
		$connectionId: Int!
		$edit: AdditionalFieldsEdit!
	) {
		saveAdditionalFields(connectionId: $connectionId, edit: $edit) {
			fields {
				id
				displayName
				reference
				isPredefined
			}
			version
			refusal {
				reason
				message
			}
		}
	}
`);

export const readAdditionalFields = async (
	connectionId: number,
): Promise<IConnectionAdditionalFields> => {
	const { connection } = await askGraphQl(additionalFieldsQuery, {
		id: connectionId,
	});
	if (connection === null) {
		throw new ApiError(404, "No such connection.");
	}
	return {
		fields: connection.additionalFields,
		concurrencyToken: connection.version,
	};
};

export const saveAdditionalFields = async (
	connectionId: number,
	{ fields, concurrencyToken, startUpdates }: ISaveAdditionalFields,
): Promise<IConnectionAdditionalFields> => {
	const { saveAdditionalFields: saved } = await askGraphQl(
		saveAdditionalFieldsMutation,
		{
			connectionId,
			edit: {
				version: concurrencyToken,
				startUpdates,
				// A field the server has not stored yet goes without an id.
				fields: fields.map(({ id, displayName, reference }) => ({
					...(id !== undefined && id > 0 && { id }),
					displayName,
					reference,
				})),
			},
		},
	);
	if (saved.fields === null || saved.version === null) {
		throw refusedSave(saved.refusal);
	}
	return { fields: saved.fields, concurrencyToken: saved.version };
};
