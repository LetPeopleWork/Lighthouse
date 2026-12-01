import { CircularProgress } from "@mui/material";
import type React from "react";
import DeleteConfirmationDialog from "../../components/Common/DeleteConfirmationDialog/DeleteConfirmationDialog";
import type { IReportOwner } from "../../models/Reports/Report";
import { useOwnerReports } from "../Common/Reports/useOwnerReports";

/** What goes with a Team or Portfolio besides itself, said once its reports have been counted. */
const reportsClauseOf = (
	isCounting: boolean,
	couldNotCount: boolean,
	count: number,
): React.ReactNode => {
	if (isCounting) {
		return (
			<>
				{" "}
				<CircularProgress
					size={14}
					aria-label="Counting its reports"
					sx={{ verticalAlign: "middle" }}
				/>
			</>
		);
	}
	if (couldNotCount) return " and any reports it has";
	if (count === 0) return null;
	if (count === 1) return " and its report";
	return ` and its ${count} reports`;
};

/** The question before a Team or Portfolio goes, naming the reports that go with it. */
const OwnerDeleteDialog: React.FC<{
	readonly owner: IReportOwner;
	readonly name: string;
	readonly open: boolean;
	readonly onConfirm: () => void;
	readonly onCancel: () => void;
}> = ({ owner, name, open, onConfirm, onCancel }) => {
	const { data, isFetching, isError } = useOwnerReports(owner);
	const clause = reportsClauseOf(
		isFetching,
		isError,
		data?.reports.length ?? 0,
	);

	return (
		<DeleteConfirmationDialog
			open={open}
			itemName={
				<>
					{name}
					{clause}
				</>
			}
			confirmDisabled={isFetching}
			onConfirm={onConfirm}
			onCancel={onCancel}
		/>
	);
};

export default OwnerDeleteDialog;
