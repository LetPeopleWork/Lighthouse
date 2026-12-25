import ContentCopyIcon from "@mui/icons-material/ContentCopy";
import FileDownloadIcon from "@mui/icons-material/FileDownload";
import GridViewIcon from "@mui/icons-material/GridView";
import ViewColumnIcon from "@mui/icons-material/ViewColumn";
import { Box, IconButton, Tooltip } from "@mui/material";
import type { GridRowId } from "@mui/x-data-grid";
import { useGridApiContext } from "@mui/x-data-grid";
import type React from "react";
import { useCallback, useEffect, useState } from "react";
import { formatLocalDate } from "../../../utils/date/localDate";
import { PREMIUM_UPGRADE_TOOLTIP } from "../../../utils/premiumUpgradeTooltip";
import GridSearchBox from "./GridSearchBox";
import type { DataGridExportTable, DataGridToolbarProps } from "./types";

const generateFileName = (exportFileName?: string): string => {
	const timestamp = formatLocalDate(new Date());
	return exportFileName
		? `${exportFileName}_${timestamp}`
		: `data_export_${timestamp}`;
};

const escapeHtml = (text: string): string => {
	return text
		.replaceAll("&", "&amp;")
		.replaceAll("<", "&lt;")
		.replaceAll(">", "&gt;")
		.replaceAll('"', "&quot;");
};

const escapeCSV = (value: string): string => {
	if (value.includes(",") || value.includes("\n") || value.includes('"')) {
		return `"${value.replaceAll('"', '""')}"`;
	}
	return value;
};

const formatCellValue = (value: unknown): string => {
	if (value === null || value === undefined) return "";
	if (typeof value === "object") return JSON.stringify(value);
	return typeof value === "string" ? value : JSON.stringify(value);
};

const headerCellHtml = (header: string): string =>
	`<th style="background-color: #30574E; color: white; font-weight: bold; text-align: left;">${escapeHtml(header)}</th>`;

const dataRowHtml = (row: string[]): string => {
	const cells = row.map((cell) => `<td>${escapeHtml(cell)}</td>`).join("");
	return `
							<tr>
								${cells}
							</tr>
						`;
};

const COPIED_STAYS_FOR_MS = 2000;

const useDataGridExport = (
	apiRef: ReturnType<typeof useGridApiContext>,
	canUsePremiumFeatures: boolean,
	exportTable?: (orderedRowIds: GridRowId[]) => DataGridExportTable,
) => {
	const [lastCopy, setLastCopy] = useState<Date | null>(null);

	useEffect(() => {
		if (lastCopy === null) return;

		const timer = setTimeout(() => setLastCopy(null), COPIED_STAYS_FOR_MS);
		return () => clearTimeout(timer);
	}, [lastCopy]);

	const getGridData = useCallback(() => {
		// Every row of the list, in its current sort order: neither the open page nor a column
		// filter narrows what is exported or copied.
		const rowIdsInSortOrder = apiRef.current.getSortedRowIds();

		// A grid that builds its own table lays out its file itself, from these same rows in
		// this same order.
		if (exportTable) {
			const { headers, rows } = exportTable(rowIdsInSortOrder);
			return { headers, dataRows: rows };
		}

		const visibleColumns = apiRef.current.getVisibleColumns();

		const headers = visibleColumns.map((col) => col.headerName || col.field);

		const dataRows = rowIdsInSortOrder.map((rowId) => {
			return visibleColumns.map((col) => {
				const value = apiRef.current.getCellValue(rowId, col.field);
				return formatCellValue(value);
			});
		});

		return { headers, dataRows };
	}, [apiRef, exportTable]);

	const handleCopyToClipboard = useCallback(async () => {
		if (!canUsePremiumFeatures) {
			console.warn("Copy to clipboard requires premium license");
			return;
		}

		try {
			const { headers, dataRows } = getGridData();
			const allRows = [headers, ...dataRows];

			const textContent = allRows.map((row) => row.join("\t")).join("\n");

			const htmlContent = `
				<table border="1" cellpadding="4" cellspacing="0" style="border-collapse: collapse;">
					<thead>
						<tr>
							${headers.map((h) => headerCellHtml(h)).join("")}
						</tr>
					</thead>
					<tbody>
						${dataRows.map((row) => dataRowHtml(row)).join("")}
					</tbody>
				</table>
			`.trim();

			const htmlBlob = new Blob([htmlContent], { type: "text/html" });
			const textBlob = new Blob([textContent], { type: "text/plain" });

			await navigator.clipboard.write([
				new ClipboardItem({
					"text/html": htmlBlob,
					"text/plain": textBlob,
				}),
			]);

			setLastCopy(new Date());
		} catch (error) {
			console.error("Failed to copy to clipboard:", error);
		}
	}, [getGridData, canUsePremiumFeatures]);

	const handleExportToCSV = useCallback(
		(fileName: string) => {
			if (!canUsePremiumFeatures) {
				console.warn("CSV export requires premium license");
				return;
			}

			try {
				const { headers, dataRows } = getGridData();

				const csvRows = dataRows.map((row) =>
					row.map((element) => escapeCSV(element)),
				);
				const allRows = [
					headers.map((header) => escapeCSV(header)),
					...csvRows,
				];
				const csvContent = allRows.map((row) => row.join(",")).join("\n");

				const bom = "\uFEFF";
				const blob = new Blob([bom + csvContent], {
					type: "text/csv;charset=utf-8;",
				});

				const url = URL.createObjectURL(blob);
				const link = document.createElement("a");
				link.href = url;
				link.download = `${fileName}.csv`;
				document.body.appendChild(link);
				link.click();
				link.remove();
				URL.revokeObjectURL(url);
			} catch (error) {
				console.error("Failed to export CSV:", error);
			}
		},
		[getGridData, canUsePremiumFeatures],
	);

	return {
		isCopied: lastCopy !== null,
		handleCopyToClipboard,
		handleExportToCSV,
	};
};

const DataGridToolbar: React.FC<DataGridToolbarProps> = ({
	canUsePremiumFeatures = false,
	enableExport = false,
	exportFileName,
	exportTable,
	onResetLayout,
	onOpenColumnOrder,
	allowColumnReorder = false,
	customActions,
	search,
}) => {
	const apiRef = useGridApiContext();

	const { isCopied, handleCopyToClipboard, handleExportToCSV } =
		useDataGridExport(apiRef, canUsePremiumFeatures, exportTable);

	const getCopyTooltipText = () => {
		if (!canUsePremiumFeatures) {
			return PREMIUM_UPGRADE_TOOLTIP;
		}
		return isCopied ? "Copied!" : "Copy to Clipboard";
	};

	const copyTooltip = getCopyTooltipText();

	const csvTooltip = canUsePremiumFeatures
		? "Export to CSV"
		: PREMIUM_UPGRADE_TOOLTIP;

	return (
		<Box
			sx={{
				display: "flex",
				gap: 0.5,
				p: 1,
				justifyContent: "flex-end",
				alignItems: "center",
				borderBottom: "1px solid",
				borderColor: "divider",
			}}
		>
			{search && <GridSearchBox {...search} />}
			{enableExport && (
				<>
					<Tooltip title={copyTooltip}>
						<span>
							<IconButton
								onClick={handleCopyToClipboard}
								disabled={!canUsePremiumFeatures}
								size="small"
								data-testid="copy-button"
							>
								<ContentCopyIcon fontSize="small" />
							</IconButton>
						</span>
					</Tooltip>
					<Tooltip title={csvTooltip}>
						<span>
							<IconButton
								onClick={() =>
									handleExportToCSV(generateFileName(exportFileName))
								}
								disabled={!canUsePremiumFeatures}
								size="small"
								data-testid="export-button"
							>
								<FileDownloadIcon fontSize="small" />
							</IconButton>
						</span>
					</Tooltip>
				</>
			)}
			{customActions}
			{onResetLayout && (
				<Tooltip title="Reset layout to defaults">
					<span>
						<IconButton
							onClick={onResetLayout}
							size="small"
							data-testid="reset-layout-button"
						>
							<GridViewIcon fontSize="small" />
						</IconButton>
					</span>
				</Tooltip>
			)}
			{allowColumnReorder && onOpenColumnOrder && (
				<Tooltip title="Reorder columns">
					<span>
						<IconButton
							onClick={onOpenColumnOrder}
							size="small"
							data-testid="open-column-order-button"
						>
							<ViewColumnIcon fontSize="small" />
						</IconButton>
					</span>
				</Tooltip>
			)}
		</Box>
	);
};

export default DataGridToolbar;
