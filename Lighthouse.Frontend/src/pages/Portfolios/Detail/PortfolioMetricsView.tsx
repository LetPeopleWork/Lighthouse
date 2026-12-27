import type React from "react";
import { useCallback, useContext, useMemo } from "react";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyOverride } from "../../../services/TerminologyContext";
import { BaseMetricsView } from "../../Common/MetricsView/BaseMetricsView";
import { ItemSizeWord } from "../../Common/MetricsView/ItemSizeWord";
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
	const { portfolioMetricsService, unitService } =
		useContext(ApiServiceContext);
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
	const itemTerms = useMemo(
		() => ({
			[TERMINOLOGY_KEYS.FEATURE]: words.itemSingular,
			[TERMINOLOGY_KEYS.FEATURES]: words.itemPlural,
		}),
		[words.itemSingular, words.itemPlural],
	);

	return (
		<TerminologyOverride terms={itemTerms}>
			<ItemSizeWord.Provider value={words.sizedBy}>
				<BaseMetricsView
					entity={portfolio}
					level={level}
					metricsService={portfolioMetricsService}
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
			</ItemSizeWord.Provider>
		</TerminologyOverride>
	);
};

export default PortfolioMetricsView;
