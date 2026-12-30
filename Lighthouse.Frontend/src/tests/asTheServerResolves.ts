import { defaultFieldResolver, type GraphQLFieldResolver } from "graphql";

/** What an item, a stored section or an offered chart says when there is nothing to say, as the server answers it. */
const UNSET: Readonly<Record<string, unknown>> = {
	"FlowItem.tags": [],
	"FlowItem.additionalFieldValues": [],
	"MetricsReportSection.showChart": true,
	"ReportTemplateChart.columns": [],
};

/** The samples say nothing of what only a list shows, so it is answered as unset. */
export const asTheServerResolves: GraphQLFieldResolver<unknown, unknown> = (
	source,
	args,
	context,
	info,
) =>
	defaultFieldResolver(source, args, context, info) ??
	UNSET[`${info.parentType.name}.${info.fieldName}`];
