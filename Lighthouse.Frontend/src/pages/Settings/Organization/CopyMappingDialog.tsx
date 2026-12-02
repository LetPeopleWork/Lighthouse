import type React from "react";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";

interface CopyMappingDialogProps {
	open: boolean;
	target: IWorkTrackingSystemConnection;
	/** The other connections of the same tracker kind as the target. */
	sources: IWorkTrackingSystemConnection[];
	onClose: () => void;
	onCopied: () => void;
}

const CopyMappingDialog: React.FC<CopyMappingDialogProps> = () => null;

export default CopyMappingDialog;
