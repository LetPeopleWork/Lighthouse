import Stack from "@mui/material/Stack";
import type React from "react";
import type { ScopedAccess } from "../../../hooks/useScopedAccess";
import { UNIT_ROLES } from "../../../models/Authorization/RbacModels";
import ScopedGroupMappingManager from "./ScopedGroupMappingManager";
import ScopedMembershipManager from "./ScopedMembershipManager";
import SystemWideRulesNotice from "./SystemWideRulesNotice";

interface UnitAccessTabProps {
	readonly levelRole: "leaf" | "upper";
	readonly unitId: number;
	/** The unit's own word, as its level names it. */
	readonly unitWord: string;
	readonly access: ScopedAccess;
	/** Shows the group list only, with no form to add a group and no way to remove one. */
	readonly groupsReadOnly: boolean;
}

/** The Access tab of a unit on any level: its members, the rules for all units that reach it, and its groups. */
const UnitAccessTab: React.FC<UnitAccessTabProps> = ({
	levelRole,
	unitId,
	unitWord,
	access,
	groupsReadOnly,
}) => {
	const { createGroupMapping, removeGroupMapping } = access;
	return (
		<Stack spacing={2}>
			<ScopedMembershipManager
				title={`${unitWord} Access`}
				members={access.members}
				allowedRoles={[...UNIT_ROLES]}
				loading={access.membersLoading}
				error={access.membersError}
				onAssignRole={access.assignRole}
				onRemoveRole={access.removeMember}
			/>
			<SystemWideRulesNotice
				levelRole={levelRole}
				unitId={unitId}
				unitWord={unitWord}
			/>
			<ScopedGroupMappingManager
				title={`${unitWord} Group Access`}
				allowedRoles={[...UNIT_ROLES]}
				groupMappingsFetcher={access.loadGroupMappings}
				onCreateMapping={createGroupMapping}
				onRemoveMapping={removeGroupMapping}
				readOnly={groupsReadOnly}
			/>
		</Stack>
	);
};

export default UnitAccessTab;
