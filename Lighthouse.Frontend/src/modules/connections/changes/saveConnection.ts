import { graphql } from "../../../generated";
import type { CreateConnectionMutation } from "../../../generated/graphql";
import type {
	EnteredConnection,
	SavedConnection,
} from "../../../models/WorkTracking/EnteredConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { trackerNamed } from "../../../services/Api/connectionAnswers";

const createConnectionMutation = graphql(`
	mutation CreateConnection($connection: NewConnection!) {
		createConnection(connection: $connection) {
			connection {
				id
				version
			}
			refusal {
				reason
				message
			}
		}
	}
`);

const editConnectionMutation = graphql(`
	mutation EditConnection($id: Int!, $edit: ConnectionEdit!) {
		editConnection(id: $id, edit: $edit) {
			connection {
				id
				version
			}
			refusal {
				reason
				message
			}
		}
	}
`);

const REFUSED = 400;
const CONFLICT = 409;

/** What is sent of an option. The state of a stored secret is the server's to say. */
export const enteredOptions = (options: IWorkTrackingSystemOption[]) =>
	options.map(({ key, value, isSecret, isOptional }) => ({
		key,
		value,
		isSecret,
		isOptional,
	}));

const savedIn = ({
	connection,
	refusal,
}: CreateConnectionMutation["createConnection"]): SavedConnection => {
	if (connection !== null) {
		return { id: connection.id, concurrencyToken: connection.version };
	}
	throw new ApiError(
		refusal?.reason === "CHANGED_MEANWHILE" ? CONFLICT : REFUSED,
		refusal?.message ?? "",
		undefined,
		undefined,
		refusal?.reason,
	);
};

const createConnection = async ({
	name,
	workTrackingSystem,
	authenticationMethodKey,
	options,
}: EnteredConnection): Promise<SavedConnection> =>
	savedIn(
		(
			await askGraphQl(createConnectionMutation, {
				connection: {
					name,
					tracker: trackerNamed(workTrackingSystem),
					signInMethod: authenticationMethodKey,
					options: enteredOptions(options),
				},
			})
		).createConnection,
	);

const editConnection = async (
	id: number,
	{
		name,
		authenticationMethodKey,
		options,
		concurrencyToken,
	}: EnteredConnection,
): Promise<SavedConnection> => {
	if (concurrencyToken === undefined) {
		throw new Error(
			"This page cannot save the connection because it does not know which version it shows. Reload the page, then try again.",
		);
	}
	return savedIn(
		(
			await askGraphQl(editConnectionMutation, {
				id,
				edit: {
					name,
					signInMethod: authenticationMethodKey,
					options: enteredOptions(options),
					version: concurrencyToken,
				},
			})
		).editConnection,
	);
};

/** Stores what was entered. Fails with the server's sentence and reason when it is refused, so a refusal cannot be taken for a success. */
export const saveConnection = (
	connection: EnteredConnection,
): Promise<SavedConnection> =>
	connection.id === null || connection.id === 0
		? createConnection(connection)
		: editConnection(connection.id, connection);
