import { graphql } from "../../../generated";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import type { ForecastedUnit } from "../reads/forecastedUnit";

const document = graphql(`
	mutation UpdateForecasts($unit: UnitKey!) {
		updateForecasts(unit: $unit) {
			requested
		}
	}
`);

/** The forecasts run in the background, so an answer only says that they were asked for. */
export async function askForForecasts(unit: ForecastedUnit): Promise<void> {
	await askGraphQl(document, { unit });
}
