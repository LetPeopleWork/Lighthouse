import Chip from "@mui/material/Chip";
import type React from "react";
import {
	useTeamsQuery,
	useUnitsOfLevelQuery,
} from "../../../hooks/useUnitLists";
import type {
	ApiKeyScopeRole,
	IApiKeyScope,
} from "../../../models/ApiKey/ApiKey";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../../../models/Mapping/UnitLevel";
import { isUpperLevel } from "../../../models/Units/unitAddress";

const ROLE_LABELS: Record<ApiKeyScopeRole, string> = {
	SystemAdmin: "System Admin",
	TeamAdmin: "Team Admin",
	UnitAdmin: "Admin",
	PortfolioAdmin: "Portfolio Admin",
	Viewer: "Viewer",
};

const levelOfScope = (scope: IApiKeyScope): number | undefined => {
	if (scope.scopeType === "System" || scope.scopeId === null) return undefined;
	// A scope from an older server names only the kind of its unit.
	return (
		scope.level ??
		(scope.scopeType === "Team" ? TEAM_LEVEL : LEVEL_ABOVE_THE_LEAF_UNITS)
	);
};

/**
 * The name of the unit a scope is limited to. Each level is read on its own, so a level that cannot be loaded
 * leaves only its own units as numbers.
 */
const useScopeTargetName = (scope: IApiKeyScope): string => {
	const level = levelOfScope(scope);
	const isAboveTheTeams = level !== undefined && isUpperLevel(level);
	const teams = useTeamsQuery({ enabled: level === TEAM_LEVEL });
	const upperUnits = useUnitsOfLevelQuery(
		isAboveTheTeams ? level : LEVEL_ABOVE_THE_LEAF_UNITS,
		{ enabled: isAboveTheTeams },
	);

	if (level === undefined) return scope.scopeType;

	const units = isAboveTheTeams ? upperUnits.answer : teams.answer;
	return (
		units?.find((unit) => unit.id === scope.scopeId)?.name ??
		`${scope.scopeType} #${scope.scopeId}`
	);
};

const ScopeChip: React.FC<{ scope: IApiKeyScope }> = ({ scope }) => {
	const targetName = useScopeTargetName(scope);
	return (
		<Chip label={`${ROLE_LABELS[scope.role]} · ${targetName}`} size="small" />
	);
};

export default ScopeChip;
