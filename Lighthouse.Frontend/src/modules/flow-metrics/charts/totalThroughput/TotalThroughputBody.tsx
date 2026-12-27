import type { MetricTotal } from "../../reads/metricTotal";
import TotalBody from "../TotalBody";

const TotalThroughputBody = ({ data }: { readonly data: MetricTotal }) => (
	<TotalBody title="Total Throughput" testId="throughput-info" data={data} />
);

export default TotalThroughputBody;
