import {
	useCallback,
	useContext,
	useLayoutEffect,
	useRef,
	useState,
} from "react";
import type {
	RbacGroupMapping,
	RbacScopedMemberSummary,
	ScopedRbacRole,
} from "../models/Authorization/RbacModels";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import { useRefreshPermissions } from "./useRbac";
import { useWords } from "./useWords";

export type ScopedAccessKind = "Team" | "Portfolio";

export interface ScopedAccess {
	members: RbacScopedMemberSummary[];
	membersLoading: boolean;
	membersError: string | undefined;
	loadMembers: () => Promise<void>;
	assignRole: (userProfileId: number, role: ScopedRbacRole) => Promise<void>;
	removeMember: (userProfileId: number) => Promise<void>;
	loadGroupMappings: () => Promise<RbacGroupMapping[]>;
	createGroupMapping: (
		groupValue: string,
		role: ScopedRbacRole,
	) => Promise<void>;
	removeGroupMapping: (mappingId: number) => Promise<void>;
}

/**
 * The members and group mappings of one unit, named by its kind, id and level. Who may see or change them stays
 * with the page, through `useRbac`; this hook only talks to the service for that scope.
 */
export const useScopedAccess = (
	scope: ScopedAccessKind,
	scopeId: number | undefined,
	level: number,
): ScopedAccess => {
	const { rbacService } = useContext(ApiServiceContext);
	const { unit } = useWords();
	const refreshPermissions = useRefreshPermissions();
	// Read through a ref so a late answer for the words changes the next message,
	// not the identity of the handlers a page effect depends on.
	const scopeWordRef = useRef("");
	const unitWord = unit(level)?.unitSingular.toLowerCase();
	// Said in front of "member", and left out where the level has no word.
	const scopeWord = unitWord ? `${unitWord} ` : "";
	useLayoutEffect(() => {
		scopeWordRef.current = scopeWord;
	}, [scopeWord]);
	const [members, setMembers] = useState<RbacScopedMemberSummary[]>([]);
	const [membersLoading, setMembersLoading] = useState(false);
	const [membersError, setMembersError] = useState<string>();

	const loadMembers = useCallback(async () => {
		if (scopeId === undefined) {
			return;
		}

		setMembersError(undefined);
		setMembersLoading(true);
		try {
			setMembers(
				scope === "Team"
					? await rbacService.getTeamMembers(scopeId)
					: await rbacService.getPortfolioMembers(scopeId),
			);
		} catch {
			setMembersError(`Failed to load ${scopeWordRef.current}members.`);
		} finally {
			setMembersLoading(false);
		}
	}, [rbacService, scope, scopeId]);

	const assignRole = useCallback(
		async (userProfileId: number, role: ScopedRbacRole) => {
			if (scopeId === undefined) {
				return;
			}

			setMembersError(undefined);
			try {
				await (scope === "Team"
					? rbacService.upsertTeamMember(scopeId, userProfileId, role)
					: rbacService.upsertPortfolioMember(scopeId, userProfileId, role));
				await Promise.all([loadMembers(), refreshPermissions()]);
			} catch {
				setMembersError(`Failed to update ${scopeWordRef.current}member role.`);
			}
		},
		[rbacService, scope, scopeId, loadMembers, refreshPermissions],
	);

	const removeMember = useCallback(
		async (userProfileId: number) => {
			if (scopeId === undefined) {
				return;
			}

			setMembersError(undefined);
			try {
				await (scope === "Team"
					? rbacService.removeTeamMember(scopeId, userProfileId)
					: rbacService.removePortfolioMember(scopeId, userProfileId));
				await Promise.all([loadMembers(), refreshPermissions()]);
			} catch {
				setMembersError(`Failed to remove ${scopeWordRef.current}member.`);
			}
		},
		[rbacService, scope, scopeId, loadMembers, refreshPermissions],
	);

	const loadGroupMappings = useCallback(() => {
		if (scopeId === undefined) {
			return Promise.resolve([]);
		}

		return scope === "Team"
			? rbacService.getTeamGroupMappings(scopeId)
			: rbacService.getPortfolioGroupMappings(scopeId);
	}, [rbacService, scope, scopeId]);

	const createGroupMapping = useCallback(
		async (groupValue: string, role: ScopedRbacRole) => {
			if (scopeId === undefined) {
				return;
			}

			await rbacService.createGroupMapping({
				groupValue,
				role,
				scopeType: scope,
				scopeId,
				level,
			});
			await refreshPermissions();
		},
		[rbacService, scope, scopeId, level, refreshPermissions],
	);

	const removeGroupMapping = useCallback(
		async (mappingId: number) => {
			if (scopeId === undefined) {
				return;
			}

			await rbacService.removeGroupMapping(mappingId);
			await refreshPermissions();
		},
		[rbacService, scopeId, refreshPermissions],
	);

	return {
		members,
		membersLoading,
		membersError,
		loadMembers,
		assignRole,
		removeMember,
		loadGroupMappings,
		createGroupMapping,
		removeGroupMapping,
	};
};
