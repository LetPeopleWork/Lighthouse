export type ApiKeyScopeRole =
	| "SystemAdmin"
	| "TeamAdmin"
	| "PortfolioAdmin"
	| "UnitAdmin"
	| "Viewer";

export type ApiKeyScopeType = "System" | "Team" | "Portfolio";

export interface IApiKeyScope {
	role: ApiKeyScopeRole;
	scopeType: ApiKeyScopeType;
	scopeId: number | null;
	/** The level of the unit the scope names; absent for System and on a scope an older server sends. */
	level?: number | null;
}

export interface IApiKeyInfo {
	id: number;
	name: string;
	description: string;
	createdAt: string;
	lastUsedAt: string | null;
	scopes: IApiKeyScope[];
}

export interface IApiKeyCreationResult {
	id: number;
	name: string;
	description: string;
	createdAt: string;
	plainTextKey: string;
}

export interface ICreateApiKeyRequest {
	name: string;
	description?: string;
	scope?: IApiKeyScope[];
}
