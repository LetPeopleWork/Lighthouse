/**
 * Everything a browser is allowed to report. A name that is not on this list is not an unknown
 * event to be dealt with later - the server refuses to read the message at all.
 *
 * The values are the words rather than numbers because that is how the server both answers and
 * reads them; a numbered mirror would name whichever member happens to sit at that position.
 */
export const UsageDataEventName = {
	TeamTabOpened: "TeamTabOpened",
	PortfolioTabOpened: "PortfolioTabOpened",
	TeamCreated: "TeamCreated",
	TeamDeleted: "TeamDeleted",
	PortfolioCreated: "PortfolioCreated",
	PortfolioDeleted: "PortfolioDeleted",
	TeamManualForecastRun: "TeamManualForecastRun",
	WorkTrackingSystemConnected: "WorkTrackingSystemConnected",
	TeamRefreshTriggered: "TeamRefreshTriggered",
	PortfolioRefreshTriggered: "PortfolioRefreshTriggered",
	OptionalFeatureToggled: "OptionalFeatureToggled",
	TeamForecastRealityCheckRun: "TeamForecastRealityCheckRun",
	TeamRefinementConfigured: "TeamRefinementConfigured",
	TeamSizingVoteCast: "TeamSizingVoteCast",
	TeamSizingReadinessReached: "TeamSizingReadinessReached",
	TeamRefinementDayVerdictShown: "TeamRefinementDayVerdictShown",
	ReportCreated: "ReportCreated",
	ReportOpened: "ReportOpened",
	ReportDeleted: "ReportDeleted",
	WorkTrackingSystemFieldsChanged: "WorkTrackingSystemFieldsChanged",
	ReportPdfExportStarted: "ReportPdfExportStarted",
	AllReportsListed: "AllReportsListed",
	ReportBulkCreationStarted: "ReportBulkCreationStarted",
	ReportBulkRemovalStarted: "ReportBulkRemovalStarted",
	ReportCombinedPdfExportStarted: "ReportCombinedPdfExportStarted",
	ParentSourcesSavedWithSeveralEntries: "ParentSourcesSavedWithSeveralEntries",
	SystemWideAccessGranted: "SystemWideAccessGranted",
	OutlierListOpened: "OutlierListOpened",
	OutlierHandlingSwitchedOff: "OutlierHandlingSwitchedOff",
	DefaultFeatureSizingSwitchedOff: "DefaultFeatureSizingSwitchedOff",
	ReportNoteAdded: "ReportNoteAdded",
	WithinSleListOpened: "WithinSleListOpened",
	WithinSleHorizonSwitched: "WithinSleHorizonSwitched",
	FeatureListSearched: "FeatureListSearched",
	LevelRenamed: "LevelRenamed",
	LevelRemoved: "LevelRemoved",
	LevelAdded: "LevelAdded",
} as const;

export type UsageDataEventName =
	(typeof UsageDataEventName)[keyof typeof UsageDataEventName];
