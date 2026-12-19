import FolderSpecialIcon from "@mui/icons-material/FolderSpecial";
import GroupsIcon from "@mui/icons-material/Groups";
import type React from "react";
import type { ReportOwnerRole } from "../../../models/Reports/Report";

/** Tells a leaf unit from an upper unit at a glance; `title` names the owner to assistive technology where nothing else does. */
export const OwnerRoleIcon: React.FC<
	Readonly<{ role: ReportOwnerRole; title?: string }>
> = ({ role, title }) => {
	const RoleIcon = role === "leaf" ? GroupsIcon : FolderSpecialIcon;
	return <RoleIcon fontSize="small" color="action" titleAccess={title} />;
};
