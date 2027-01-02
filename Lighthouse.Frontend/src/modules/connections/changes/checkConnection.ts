import { graphql } from "../../../generated";
import {
	type IConnectionValidationResult,
	readConnectionValidation,
} from "../../../models/WorkTracking/ConnectionValidationResult";
import type { EnteredConnection } from "../../../models/WorkTracking/EnteredConnection";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { trackerNamed } from "../../../services/Api/connectionAnswers";
import { enteredOptions } from "./saveConnection";

const checkConnectionMutation = graphql(`
	mutation CheckConnection($connection: ConnectionToCheck!) {
		checkConnection(connection: $connection) {
			code
			message
			technicalDetails
			field
		}
	}
`);

const PASSED = "valid";

/** Asks the tracker whether it accepts what was entered, before anything is saved. */
export const checkConnection = async ({
	id,
	workTrackingSystem,
	authenticationMethodKey,
	options,
}: EnteredConnection): Promise<IConnectionValidationResult> => {
	const { code, message, technicalDetails, field } = (
		await askGraphQl(checkConnectionMutation, {
			connection: {
				id: id || null,
				tracker: trackerNamed(workTrackingSystem),
				signInMethod: authenticationMethodKey,
				options: enteredOptions(options),
			},
		})
	).checkConnection;
	return readConnectionValidation({
		isValid: code === PASSED,
		code,
		message,
		technicalDetails,
		fieldName: field,
	});
};
