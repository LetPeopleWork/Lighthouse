import type React from "react";
import { useCallback, useContext } from "react";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import { WordsOfUnit } from "../../../modules/flow-metrics";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { BaseMetricsView } from "../../Common/MetricsView/BaseMetricsView";
import { useOwnerMetricsSettings } from "../../Common/MetricsView/useOwnerMetricsSettings";

interface PortfolioMetricsViewProps {
	portfolio: IUpperUnit;
	/** The level of the unit whose settings the metrics read. */
	level: number;
}

const PortfolioMetricsView: React.FC<PortfolioMetricsViewProps> = ({
	portfolio,
	level,
}) => {
	const { unitService } = useContext(ApiServiceContext);
	const getSettingsOfUnit = useCallback(
		(unitId: number) => unitService.getUnitSettings(level, unitId),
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
	} = useOwnerMetricsSettings(portfolio.id, getSettingsOfUnit, "portfolio");

	const words = useLevelItemWords()(level);
	return (
		<WordsOfUnit level={level}>
			<BaseMetricsView
				entity={portfolio}
				level={level}
				title={words.itemPlural}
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
		</WordsOfUnit>
	);
};

export default PortfolioMetricsView;
