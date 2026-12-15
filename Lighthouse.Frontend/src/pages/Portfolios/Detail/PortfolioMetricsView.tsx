import type React from "react";
import { useCallback, useContext } from "react";
import type { IPortfolio } from "../../../models/Portfolio/Portfolio";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../services/TerminologyContext";
import { BaseMetricsView } from "../../Common/MetricsView/BaseMetricsView";
import { useOwnerMetricsSettings } from "../../Common/MetricsView/useOwnerMetricsSettings";

interface PortfolioMetricsViewProps {
	portfolio: IPortfolio;
	/** The level of the unit whose settings the metrics read. */
	level: number;
}

const PortfolioMetricsView: React.FC<PortfolioMetricsViewProps> = ({
	portfolio,
	level,
}) => {
	const { portfolioMetricsService, unitService } =
		useContext(ApiServiceContext);
	const getPortfolioSettings = useCallback(
		(portfolioId: number) => unitService.getUnitSettings(level, portfolioId),
		[unitService, level],
	);
	const {
		doingStates,
		doingStatesStatus,
		waitStates,
		stateMappings,
		cycleTimeDefinitions,
		hasBlockedConfig,
		stalenessThresholdDays,
		blockedStalenessThresholdDays,
	} = useOwnerMetricsSettings(portfolio.id, getPortfolioSettings, "portfolio");

	const { getTerm } = useTerminology();
	const featuresTerm = getTerm(TERMINOLOGY_KEYS.FEATURES);

	return (
		<BaseMetricsView
			entity={portfolio}
			metricsService={portfolioMetricsService}
			title={featuresTerm}
			defaultDateRange={90}
			hasBlockedConfig={hasBlockedConfig}
			doingStates={doingStates}
			doingStatesStatus={doingStatesStatus}
			waitStates={waitStates}
			stateMappings={stateMappings}
			cycleTimeDefinitions={cycleTimeDefinitions}
			stalenessThresholdDays={stalenessThresholdDays}
			blockedStalenessThresholdDays={blockedStalenessThresholdDays}
		/>
	);
};

export default PortfolioMetricsView;
