import type { IApiKeyInfo } from "../models/ApiKey/ApiKey";
import type { IPortfolioSettings } from "../models/Portfolio/PortfolioSettings";
import type { ITeamSettings } from "../models/Team/TeamSettings";
import type { IWorkItem } from "../models/WorkItem";
import { formatLocalDate } from "../utils/date/localDate";

export function generateWorkItemMapForRunChart(rawDataInput: number[]) {
	const workItemsPerUnitOfTime: { [key: number]: IWorkItem[] } = {};

	let counter = 0;
	for (let day = 0; day < rawDataInput.length; day++) {
		const itemCount = rawDataInput[day];
		workItemsPerUnitOfTime[day] = [];

		// For each day, generate the required number of work items
		for (let i = 0; i < itemCount; i++) {
			const workItem = generateWorkItem(counter++);
			workItemsPerUnitOfTime[day].push(workItem);
		}
	}

	return workItemsPerUnitOfTime;
}

export function createMockTeamSettings(): ITeamSettings {
	return {
		id: 1,
		name: "Team A",
		throughputHistory: 30,
		useFixedDatesForThroughput: false,
		throughputHistoryStartDate: new Date(),
		throughputHistoryEndDate: new Date(),
		featureWIP: 1,
		dataRetrievalValue: "Query",
		workItemTypes: ["Bug", "Story"],
		workTrackingSystemConnectionId: 1,
		parentOverrideAdditionalFieldDefinitionId: null,
		toDoStates: ["New"],
		doingStates: ["Active"],
		doneStates: ["Done"],
		estimationAdditionalFieldDefinitionId: null,
		estimationUnit: null,
		useNonNumericEstimation: false,
		estimationCategoryValues: [],
		serviceLevelExpectationProbability: 0,
		serviceLevelExpectationRange: 0,
		systemWIPLimit: 0,
		stateMappings: [],
		doneItemsCutoffDays: 180,
		processBehaviourChartBaselineStartDate: null,
		processBehaviourChartBaselineEndDate: null,
		stalenessThresholdDays: 7,
		blockedStalenessThresholdDays: 0,
	};
}

export function createMockProjectSettings(): IPortfolioSettings {
	return {
		id: 1,
		name: "Project A",
		workItemTypes: ["Epic"],
		dataRetrievalValue: "Query",
		usePercentileToCalculateDefaultAmountOfWorkItems: false,
		defaultAmountOfWorkItemsPerFeature: 15,
		defaultWorkItemPercentile: 85,
		percentileHistoryInDays: 90,
		workTrackingSystemConnectionId: 1,
		sizeEstimateAdditionalFieldDefinitionId: null,
		featureOwnerAdditionalFieldDefinitionId: null,
		estimationAdditionalFieldDefinitionId: null,
		estimationUnit: null,
		useNonNumericEstimation: false,
		estimationCategoryValues: [],
		toDoStates: ["New"],
		doingStates: ["Active"],
		doneStates: ["Done"],
		overrideRealChildCountStates: [""],
		serviceLevelExpectationProbability: 0,
		serviceLevelExpectationRange: 0,
		systemWIPLimit: 0,
		parentOverrideAdditionalFieldDefinitionId: null,
		dependencyOverrideAdditionalFieldDefinitionId: null,
		ignoreDependencies: false,
		stateMappings: [],
		doneItemsCutoffDays: 365,
		processBehaviourChartBaselineStartDate: null,
		processBehaviourChartBaselineEndDate: null,
		stalenessThresholdDays: 14,
		blockedStalenessThresholdDays: 0,
		infersDefaultFeatureSize: true,
	};
}

export function generateApiKeyInfo(
	overrides: Partial<IApiKeyInfo> = {},
): IApiKeyInfo {
	return {
		id: 1,
		name: "CI Key",
		description: "For CI",
		createdAt: "2026-01-01T00:00:00Z",
		lastUsedAt: null,
		keyStart: "lh_ab12cd34",
		scopes: [],
		...overrides,
	};
}

export function generateWorkItem(id: number): IWorkItem {
	// Random date between now and 30 days ago
	const getRandomDate = (maxDaysAgo: number) => {
		const today = new Date();
		const daysAgo = Math.floor(Math.random() * (maxDaysAgo + 1));
		const date = new Date(today);
		date.setDate(today.getDate() - daysAgo);
		return date;
	};

	// Generate random work item
	const startedDate = getRandomDate(30);
	// Closed date must be after start date (or same day)
	const daysAfterStart = Math.floor(
		Math.random() * (30 - (30 - startedDate.getDate()) + 1),
	);

	const closedDate = new Date(startedDate);
	closedDate.setDate(startedDate.getDate() + daysAfterStart);

	const potentialStates = [
		"In Progress",
		"In Discovery",
		"Ready for Testing",
		"In Q&A Testing",
		"Peer Review",
		"Testing Completed",
		"Ready for Release",
	];
	const state =
		potentialStates[Math.floor(Math.random() * potentialStates.length)];

	return {
		name: `Work Item that has a very long name so I can test whether the text wrapping works so I'm just adding more text and see whenever it's getting too big. I wonder what people think, don't they know titles should be short - put all that other stuff in the description...anyway, is this wrapped? - ${id}`,
		id: id,
		referenceId: `WI-${id}`,
		url: `https://example.com/work-items/${id}`,
		state: state,
		stateCategory: "Doing",
		type: "Feature",
		workItemAge: Math.floor(Math.random() * (19 - 3 + 1)) + 3,
		startedDate,
		closedDate,
		startedDay: formatLocalDate(startedDate),
		closedDay: formatLocalDate(closedDate),
		cycleTime: daysAfterStart + 1,
		parentWorkItemReference: "",
		isBlocked: Math.random() < 0.5,
	};
}
