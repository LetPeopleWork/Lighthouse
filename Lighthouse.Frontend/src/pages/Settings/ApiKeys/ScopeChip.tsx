import Chip from "@mui/material/Chip";
import type React from "react";
import {
	type UnitChoice,
	usePortfoliosQuery,
	useTeamsQuery,
	useUnitsOfLevelQuery,
} from "../../../hooks/useUnitLists";
import type {
	ApiKeyScopeRole,
	IApiKeyScope,
} from "../../../models/ApiKey/ApiKey";
import type { UpperUnitLevel } from "../../../models/Mapping/UnitLevel";
import { isUpperLevel } from "../../../models/Units/unitAddress";

const ROLE_LABELS: Record<ApiKeyScopeRole, string> = {
	SystemAdmin: "System Admin",
	TeamAdmin: "Team Admin",
	UnitAdmin: "Admin",
	PortfolioAdmin: "Portfolio Admin",
	Viewer: "Viewer",
};

interface ScopeProps {
	scope: IApiKeyScope;
}

const LabelledChip: React.FC<ScopeProps & { targetName: string }> = ({
	scope,
	targetName,
}) => (
	<Chip label={`${ROLE_LABELS[scope.role]} · ${targetName}`} size="small" />
);

/** A unit that is not in the answer, or whose list cannot be loaded, keeps its number. */
const UnitChip: React.FC<ScopeProps & { units: UnitChoice[] | undefined }> = ({
	scope,
	units,
}) => (
	<LabelledChip
		scope={scope}
		targetName={
			units?.find((unit) => unit.id === scope.scopeId)?.name ??
			`${scope.scopeType} #${scope.scopeId}`
		}
	/>
);

const TeamChip: React.FC<ScopeProps> = ({ scope }) => (
	<UnitChip scope={scope} units={useTeamsQuery().answer} />
);

// Each level is read on its own, so a level that cannot be loaded leaves only its own units as numbers.
const UpperUnitChip: React.FC<ScopeProps & { level: UpperUnitLevel }> = ({
	scope,
	level,
}) => <UnitChip scope={scope} units={useUnitsOfLevelQuery(level).answer} />;

// An older server names only the kind of the unit, and such a unit is a Portfolio.
const PortfolioChip: React.FC<ScopeProps> = ({ scope }) => (
	<UnitChip scope={scope} units={usePortfoliosQuery().answer} />
);

const ScopeChip: React.FC<ScopeProps> = ({ scope }) => {
	if (scope.scopeType === "System" || scope.scopeId === null) {
		return <LabelledChip scope={scope} targetName={scope.scopeType} />;
	}
	if (scope.scopeType === "Team") return <TeamChip scope={scope} />;

	const level = scope.level ?? undefined;
	return level !== undefined && isUpperLevel(level) ? (
		<UpperUnitChip scope={scope} level={level} />
	) : (
		<PortfolioChip scope={scope} />
	);
};

export default ScopeChip;
