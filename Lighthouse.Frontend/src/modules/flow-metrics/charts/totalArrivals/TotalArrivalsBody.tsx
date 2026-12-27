import type { MetricTotal } from "../../reads/metricTotal";
import TotalBody from "../TotalBody";

const TotalArrivalsBody = ({ data }: { readonly data: MetricTotal }) => (
	<TotalBody title="Total Arrivals" testId="arrivals-info" data={data} />
);

export default TotalArrivalsBody;
