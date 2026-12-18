import AddIcon from "@mui/icons-material/Add";
import ContentCopyIcon from "@mui/icons-material/ContentCopy";
import DeleteIcon from "@mui/icons-material/Delete";
import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import Accordion from "@mui/material/Accordion";
import AccordionDetails from "@mui/material/AccordionDetails";
import AccordionSummary from "@mui/material/AccordionSummary";
import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import CircularProgress from "@mui/material/CircularProgress";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogTitle from "@mui/material/DialogTitle";
import IconButton from "@mui/material/IconButton";
import Stack from "@mui/material/Stack";
import Table from "@mui/material/Table";
import TableBody from "@mui/material/TableBody";
import TableCell from "@mui/material/TableCell";
import TableContainer from "@mui/material/TableContainer";
import TableHead from "@mui/material/TableHead";
import TableRow from "@mui/material/TableRow";
import TextField from "@mui/material/TextField";
import Tooltip from "@mui/material/Tooltip";
import Typography from "@mui/material/Typography";
import type React from "react";
import {
	useCallback,
	useContext,
	useEffect,
	useId,
	useMemo,
	useState,
} from "react";
import { useLevels } from "../../../hooks/useLevels";
import { useRbac } from "../../../hooks/useRbac";
import {
	type UnitChoice,
	usePortfoliosQuery,
	useTeamsQuery,
	useUnitsOfLevelsQuery,
} from "../../../hooks/useUnitLists";
import type {
	ApiKeyScopeRole,
	IApiKeyInfo,
	IApiKeyScope,
	ICreateApiKeyRequest,
} from "../../../models/ApiKey/ApiKey";
import { AuthMode } from "../../../models/Auth/AuthModels";
import { type ILevel, inOrdinalOrder } from "../../../models/Levels/Level";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { fireAndForget } from "../../../utils/fireAndForget";
import ScopeRowList, { type IScopeRow } from "./ScopeRowList";

interface CreateApiKeyDialogProps {
	open: boolean;
	onClose: () => void;
	onCreated: () => void;
}

const isScopeRowComplete = (row: IScopeRow): boolean =>
	row.role !== undefined &&
	row.scopeType !== undefined &&
	row.scopeId !== undefined &&
	row.scopeId !== null;

const toApiKeyScopes = (rows: IScopeRow[]): IApiKeyScope[] =>
	rows.filter(isScopeRowComplete).map((row) => ({
		role: row.role as IApiKeyScope["role"],
		scopeType: row.scopeType as IApiKeyScope["scopeType"],
		scopeId: row.scopeId as number,
		...(row.level === undefined ? {} : { level: row.level }),
	}));

const resolveCreateErrorMessage = (error: unknown): string => {
	if (error instanceof ApiError && error.message) {
		return error.message;
	}
	return "Failed to create API key. Please try again.";
};

const ROLE_LABELS: Record<ApiKeyScopeRole, string> = {
	SystemAdmin: "System Admin",
	TeamAdmin: "Team Admin",
	UnitAdmin: "Admin",
	PortfolioAdmin: "Portfolio Admin",
	Viewer: "Viewer",
};

interface IScopeLookup {
	teams: Map<number, string>;
	portfolios: Map<number, string>;
}

const resolveScopeTargetName = (
	scope: IApiKeyScope,
	lookup: IScopeLookup,
): string => {
	if (scope.scopeType === "System") return "System";
	if (scope.scopeId === null) return scope.scopeType;
	if (scope.scopeType === "Team") {
		return lookup.teams.get(scope.scopeId) ?? `Team #${scope.scopeId}`;
	}
	return lookup.portfolios.get(scope.scopeId) ?? `Portfolio #${scope.scopeId}`;
};

const renderScopeCell = (
	scopes: IApiKeyScope[],
	lookup: IScopeLookup,
): React.ReactNode => {
	if (scopes.length === 0) {
		return <Chip label="Unrestricted" size="small" variant="outlined" />;
	}
	return (
		<Stack direction="row" spacing={0.5} sx={{ flexWrap: "wrap" }} useFlexGap>
			{scopes.map((scope, index) => {
				const roleLabel = ROLE_LABELS[scope.role];
				const targetLabel = resolveScopeTargetName(scope, lookup);
				const key = `${scope.role}-${scope.scopeType}-${scope.scopeId ?? "null"}-${index}`;
				return (
					<Chip
						key={key}
						label={`${roleLabel} · ${targetLabel}`}
						size="small"
					/>
				);
			})}
		</Stack>
	);
};

const requiresScopeLookup = (keys: IApiKeyInfo[]): boolean =>
	keys.some((key) =>
		key.scopes.some(
			(scope) => scope.scopeType === "Team" || scope.scopeType === "Portfolio",
		),
	);

const CreateApiKeyDialog: React.FC<CreateApiKeyDialogProps> = ({
	open,
	onClose,
	onCreated,
}) => {
	const [name, setName] = useState("");
	const [description, setDescription] = useState("");
	const [createdKey, setCreatedKey] = useState<string | null>(null);
	const [copied, setCopied] = useState(false);
	const [loading, setLoading] = useState(false);
	const [error, setError] = useState<string | null>(null);
	const [scopeExpanded, setScopeExpanded] = useState(false);
	const [scopeRows, setScopeRows] = useState<IScopeRow[]>([]);
	const [scopeLevels, setScopeLevels] = useState<ILevel[]>([]);
	const [unitsOfLevel, setUnitsOfLevel] = useState<Map<number, UnitChoice[]>>(
		new Map(),
	);
	const [scopeDataLoaded, setScopeDataLoaded] = useState(false);

	const { apiKeyService } = useContext(ApiServiceContext);
	const rbac = useRbac();
	const titleId = useId();

	const needsScopeOptions = open && scopeExpanded && !scopeDataLoaded;
	const levelsRead = useLevels();
	const levelIds = useMemo(
		() => levelsRead.answer?.map((level) => level.level),
		[levelsRead.answer],
	);
	const unitsRead = useUnitsOfLevelsQuery(levelIds, {
		enabled: needsScopeOptions,
	});

	useEffect(() => {
		if (!needsScopeOptions) return;
		if (levelsRead.isLoading) return;
		if (levelsRead.answer && unitsRead.isLoading) return;

		// Levels or units that could not be loaded leave the picker without levels, as a failed load always did.
		if (levelsRead.answer && unitsRead.answer) {
			setScopeLevels(inOrdinalOrder(levelsRead.answer));
			setUnitsOfLevel(unitsRead.answer);
		} else {
			setScopeLevels([]);
			setUnitsOfLevel(new Map());
		}
		setScopeDataLoaded(true);
	}, [needsScopeOptions, levelsRead, unitsRead]);

	const hasIncompleteScopeRow = scopeRows.some(
		(row) => !isScopeRowComplete(row),
	);
	const submitDisabled = !name.trim() || loading || hasIncompleteScopeRow;

	const handleCreate = async () => {
		if (!name.trim()) return;

		setLoading(true);
		setError(null);

		const completedScopes = toApiKeyScopes(scopeRows);
		const request: ICreateApiKeyRequest = {
			name: name.trim(),
			description: description.trim() || undefined,
		};
		if (completedScopes.length > 0) {
			request.scope = completedScopes;
		}

		try {
			const result = await apiKeyService.createApiKey(request);
			setCreatedKey(result.plainTextKey);
			onCreated(); // refreshes the key list in the parent; does NOT close the dialog
		} catch (error_) {
			setError(resolveCreateErrorMessage(error_));
		} finally {
			setLoading(false);
		}
	};

	const handleCopy = async () => {
		if (!createdKey) return;
		await navigator.clipboard.writeText(createdKey);
		setCopied(true);
		setTimeout(() => setCopied(false), 2000);
	};

	const handleClose = () => {
		setName("");
		setDescription("");
		setCreatedKey(null);
		setCopied(false);
		setError(null);
		setScopeExpanded(false);
		setScopeRows([]);
		setScopeLevels([]);
		setUnitsOfLevel(new Map());
		setScopeDataLoaded(false);
		onClose();
	};

	return (
		<Dialog
			open={open}
			onClose={handleClose}
			aria-labelledby={titleId}
			fullWidth
			maxWidth="sm"
		>
			<DialogTitle id={titleId}>
				{createdKey ? "API Key Created" : "Create New API Key"}
			</DialogTitle>
			<DialogContent>
				{createdKey ? (
					<Box>
						<Alert severity="warning" sx={{ mb: 2 }}>
							This is the only time the key will be shown. Copy it now — it
							cannot be retrieved later.
						</Alert>
						<Box
							sx={{
								display: "flex",
								alignItems: "center",
								gap: 1,
								p: 1,
								bgcolor: "action.hover",
								borderRadius: 1,
								fontFamily: "monospace",
								wordBreak: "break-all",
							}}
						>
							<Typography
								variant="body2"
								sx={{ fontFamily: "monospace", flex: 1 }}
								data-testid="created-api-key-value"
							>
								{createdKey}
							</Typography>
							<Tooltip title={copied ? "Copied!" : "Copy to clipboard"}>
								<IconButton
									onClick={handleCopy}
									size="small"
									data-testid="copy-api-key-button"
									aria-label="Copy API key"
								>
									<ContentCopyIcon fontSize="small" />
								</IconButton>
							</Tooltip>
						</Box>
					</Box>
				) : (
					<Box sx={{ display: "flex", flexDirection: "column", gap: 2, pt: 1 }}>
						{error && <Alert severity="error">{error}</Alert>}
						<TextField
							label="Name"
							value={name}
							onChange={(e) => setName(e.target.value)}
							required
							fullWidth
							slotProps={{ htmlInput: { "data-testid": "api-key-name-input" } }}
						/>
						<TextField
							label="Description (optional)"
							value={description}
							onChange={(e) => setDescription(e.target.value)}
							fullWidth
							multiline
							rows={2}
							slotProps={{
								htmlInput: { "data-testid": "api-key-description-input" },
							}}
						/>
						{rbac.isRbacEnabled && (
							<Accordion
								defaultExpanded={false}
								expanded={scopeExpanded}
								onChange={(_, expanded) => setScopeExpanded(expanded)}
								data-testid="scope-accordion"
							>
								<AccordionSummary
									expandIcon={<ExpandMoreIcon />}
									data-testid="scope-accordion-summary"
								>
									<Typography variant="body2">
										Restrict scope (optional)
									</Typography>
								</AccordionSummary>
								<AccordionDetails>
									{scopeDataLoaded ? (
										<ScopeRowList
											rows={scopeRows}
											onChange={setScopeRows}
											levels={scopeLevels}
											unitsOfLevel={unitsOfLevel}
										/>
									) : (
										<Box
											sx={{ display: "flex", justifyContent: "center", p: 2 }}
											data-testid="scope-data-loading"
										>
											<CircularProgress size={24} />
										</Box>
									)}
								</AccordionDetails>
							</Accordion>
						)}
					</Box>
				)}
			</DialogContent>
			<DialogActions>
				{createdKey ? (
					<Button onClick={handleClose} data-testid="api-key-done-button">
						Done
					</Button>
				) : (
					<>
						<Button onClick={handleClose}>Cancel</Button>
						<Button
							onClick={handleCreate}
							variant="contained"
							disabled={submitDisabled}
							data-testid="create-api-key-submit-button"
						>
							{loading ? "Creating..." : "Create"}
						</Button>
					</>
				)}
			</DialogActions>
		</Dialog>
	);
};

const ApiKeysSettings: React.FC = () => {
	const [keys, setKeys] = useState<IApiKeyInfo[]>([]);
	const [createDialogOpen, setCreateDialogOpen] = useState(false);
	const [error, setError] = useState<string | null>(null);
	const [authEnabled, setAuthEnabled] = useState<boolean | null>(null);
	const [teamLookup, setTeamLookup] = useState<Map<number, string>>(new Map());
	const [portfolioLookup, setPortfolioLookup] = useState<Map<number, string>>(
		new Map(),
	);
	const [scopeLookupLoaded, setScopeLookupLoaded] = useState(false);

	const { apiKeyService, authService } = useContext(ApiServiceContext);
	const rbac = useRbac();
	const needsScopeLookup =
		rbac.isRbacEnabled && !scopeLookupLoaded && requiresScopeLookup(keys);
	const teamsRead = useTeamsQuery({ enabled: needsScopeLookup });
	const portfoliosRead = usePortfoliosQuery({ enabled: needsScopeLookup });

	const fetchKeys = useCallback(async () => {
		try {
			const data = await apiKeyService.getApiKeys();
			setKeys(data);
		} catch {
			setError("Failed to load API keys.");
		}
	}, [apiKeyService]);

	useEffect(() => {
		const initialize = async () => {
			try {
				const runtimeAuthStatus = await authService.getRuntimeAuthStatus();
				const isAuthEnabled = runtimeAuthStatus.mode === AuthMode.Enabled;
				setAuthEnabled(isAuthEnabled);

				if (!isAuthEnabled) {
					setKeys([]);
					return;
				}

				await fetchKeys();
			} catch {
				setError("Failed to load API keys.");
			}
		};

		fireAndForget(initialize());
	}, [authService, fetchKeys]);

	useEffect(() => {
		if (!needsScopeLookup) return;
		if (teamsRead.isLoading || portfoliosRead.isLoading) return;

		// Each list fills its own lookup; one that could not be loaded leaves its names out.
		if (teamsRead.answer) {
			setTeamLookup(
				new Map(teamsRead.answer.map((team) => [team.id, team.name])),
			);
		}
		if (portfoliosRead.answer) {
			setPortfolioLookup(
				new Map(
					portfoliosRead.answer.map((portfolio) => [
						portfolio.id,
						portfolio.name,
					]),
				),
			);
		}
		setScopeLookupLoaded(true);
	}, [needsScopeLookup, teamsRead, portfoliosRead]);

	const handleDelete = async (id: number) => {
		try {
			await apiKeyService.deleteApiKey(id);
			setKeys((prev) => prev.filter((k) => k.id !== id));
		} catch {
			setError("Failed to delete API key.");
		}
	};

	const scopeLookup: IScopeLookup = {
		teams: teamLookup,
		portfolios: portfolioLookup,
	};
	const showScopesColumn = rbac.isRbacEnabled;

	let keysContent: React.ReactNode;
	if (authEnabled === false) {
		keysContent = (
			<Typography variant="body2" color="text.secondary">
				Enable authentication to manage API keys.
			</Typography>
		);
	} else if (keys.length === 0) {
		keysContent = (
			<Typography
				variant="body2"
				color="text.secondary"
				data-testid="no-api-keys-message"
			>
				No API keys configured. Create one to allow CLI and MCP clients to
				authenticate.
			</Typography>
		);
	} else {
		keysContent = (
			<TableContainer>
				<Table data-testid="api-keys-table" size="small">
					<TableHead>
						<TableRow>
							<TableCell>Name</TableCell>
							<TableCell>Description</TableCell>
							{showScopesColumn && <TableCell>Scopes</TableCell>}
							<TableCell>Created At</TableCell>
							<TableCell>Last Used</TableCell>
							<TableCell align="right">Actions</TableCell>
						</TableRow>
					</TableHead>
					<TableBody>
						{keys.map((key) => (
							<TableRow key={key.id} data-testid={`api-key-row-${key.id}`}>
								<TableCell>{key.name}</TableCell>
								<TableCell>{key.description}</TableCell>
								{showScopesColumn && (
									<TableCell>
										{renderScopeCell(key.scopes, scopeLookup)}
									</TableCell>
								)}
								<TableCell>
									{new Date(key.createdAt).toLocaleDateString()}
								</TableCell>
								<TableCell>
									{key.lastUsedAt
										? new Date(key.lastUsedAt).toLocaleDateString()
										: "Never"}
								</TableCell>
								<TableCell align="right">
									<Tooltip title="Delete API key">
										<IconButton
											onClick={() => handleDelete(key.id)}
											size="small"
											color="error"
											data-testid={`delete-api-key-${key.id}`}
											aria-label={`Delete API key ${key.name}`}
										>
											<DeleteIcon fontSize="small" />
										</IconButton>
									</Tooltip>
								</TableCell>
							</TableRow>
						))}
					</TableBody>
				</Table>
			</TableContainer>
		);
	}

	return (
		<Box>
			{authEnabled === false && (
				<Alert
					severity="info"
					data-testid="api-keys-disabled-message"
					sx={{ mb: 2 }}
				>
					Authentication is not enabled. API keys are unavailable until auth is
					enabled.
				</Alert>
			)}
			{error && (
				<Alert severity="error" sx={{ mb: 2 }}>
					{error}
				</Alert>
			)}
			<Box sx={{ display: "flex", justifyContent: "flex-end", mb: 2 }}>
				<Button
					variant="contained"
					startIcon={<AddIcon />}
					onClick={() => setCreateDialogOpen(true)}
					data-testid="create-api-key-button"
					disabled={authEnabled !== true}
				>
					New API Key
				</Button>
			</Box>

			{keysContent}

			<CreateApiKeyDialog
				open={createDialogOpen}
				onClose={() => setCreateDialogOpen(false)}
				onCreated={() => {
					// Only refresh the list; the dialog stays open to show the plaintext key.
					// It closes only when the user clicks Done (which calls onClose).
					fetchKeys().catch((error) => {
						console.error("Error fetching API keys:", error);
					});
				}}
			/>
		</Box>
	);
};

export default ApiKeysSettings;
