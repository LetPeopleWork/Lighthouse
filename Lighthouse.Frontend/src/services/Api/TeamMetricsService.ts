import type { IFeature } from "../../models/Feature";
import type { IForecastInputCandidates } from "../../models/Forecasts/ForecastInputCandidates";
import type { IFeaturesWorkedOnInfo } from "../../models/Metrics/InfoWidgetData";
import { type ISleRisk, SleRiskSchema } from "../../models/Metrics/SleRisk";
import {
	type OpenToReader,
	openToReaderSchema,
} from "../../models/OpenToReader";
import type { IWorkItem } from "../../models/WorkItem";
import { BaseMetricsService, type ITeamMetricsService } from "./MetricsService";

export class TeamMetricsService
	extends BaseMetricsService<IWorkItem>
	implements ITeamMetricsService
{
	constructor() {
		super("teams");
	}

	getFeaturesInProgress(
		teamId: number,
		asOfDate: Date,
	): Promise<OpenToReader<IWorkItem>> {
		return this.withErrorHandling(async () => {
			const year = asOfDate.getFullYear();
			const month = String(asOfDate.getMonth() + 1).padStart(2, "0");
			const day = String(asOfDate.getDate()).padStart(2, "0");
			const formattedDate = `${year}-${month}-${day}`;

			const response = await this.apiService.get<unknown>(
				`/teams/${teamId}/metrics/featuresInProgress?asOfDate=${formattedDate}`,
			);

			const { items, hiddenCount } = BaseMetricsService.parse(
				openToReaderSchema<IWorkItem>(),
				response.data,
			);
			return {
				items: items.map((workItem) => {
					workItem.startedDate = new Date(workItem.startedDate);
					workItem.closedDate = new Date(workItem.closedDate);
					return workItem;
				}),
				hiddenCount,
			};
		});
	}

	protected override readFeaturesForSizeChart(
		data: unknown,
	): OpenToReader<IFeature> {
		return BaseMetricsService.parse(openToReaderSchema<IFeature>(), data);
	}

	getSleRisk(teamId: number): Promise<ISleRisk[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<ISleRisk[]>(
				`/teams/${teamId}/metrics/sleRisk`,
			);

			return BaseMetricsService.parse(SleRiskSchema.array(), response.data);
		});
	}

	getForecastInputCandidates(
		teamId: number,
	): Promise<IForecastInputCandidates> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IForecastInputCandidates>(
				`/teams/${teamId}/metrics/forecastInputCandidates`,
			);
			return response.data;
		});
	}

	getFeaturesWorkedOnInfo(
		teamId: number,
		startDate: Date,
		endDate: Date,
	): Promise<IFeaturesWorkedOnInfo> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IFeaturesWorkedOnInfo>(
				`/teams/${teamId}/metrics/featuresWorkedOnInfo?${this.getDateFormatString(startDate, endDate)}`,
			);
			return response.data;
		});
	}
}
