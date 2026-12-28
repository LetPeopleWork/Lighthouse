import type { InternalAxiosRequestConfig } from "axios";
import {
	type DocumentNode,
	type FieldNode,
	Kind,
	parse,
	type SelectionNode,
	valueFromASTUntyped,
} from "graphql";
import sample from "../modules/flow-metrics/samples/time-and-blocked-answers.json";

/** Stands in for the server where the charts of where time goes are asked about, with the committed sample answers. */
type Values = Record<string, unknown>;

export type Question = {
	readonly document: DocumentNode;
	readonly variables: Values;
};

export type Answers = {
	readonly flowMetrics: Values;
	readonly flowMetricsOn: Values;
};

export const questionIn = (config: InternalAxiosRequestConfig): Question => {
	const { query, variables } = JSON.parse(config.data);
	return { document: parse(query), variables };
};

const isField = (node: SelectionNode): node is FieldNode =>
	node.kind === Kind.FIELD;

/** The fields a question asks for at one place, with those of its fragments. */
const fieldsAt = (
	nodes: readonly SelectionNode[],
	document: DocumentNode,
): FieldNode[] =>
	nodes.flatMap((node) => {
		if (isField(node)) return [node];
		const fragment =
			node.kind === Kind.INLINE_FRAGMENT
				? node
				: document.definitions.find(
						(definition) =>
							definition.kind === Kind.FRAGMENT_DEFINITION &&
							definition.name.value === node.name.value,
					);
		return fragment && "selectionSet" in fragment && fragment.selectionSet
			? fieldsAt(fragment.selectionSet.selections, document)
			: [];
	});

const argumentsOf = (field: FieldNode, variables: Values): Values =>
	Object.fromEntries(
		(field.arguments ?? []).map(({ name, value }) => [
			name.value,
			valueFromASTUntyped(value, variables),
		]),
	);

const below = (field: FieldNode, document: DocumentNode) =>
	fieldsAt(field.selectionSet?.selections ?? [], document);
const unitsAsked = (document: DocumentNode): FieldNode[] =>
	document.definitions.flatMap((definition) =>
		definition.kind === Kind.OPERATION_DEFINITION
			? fieldsAt(definition.selectionSet.selections, document)
			: [],
	);

/** Each thing asked for, with the unit, the range or day and its own choices. */
export const askedIn = ({ document, variables }: Question) =>
	unitsAsked(document).flatMap((unit) =>
		below(unit, document).flatMap((metrics) =>
			below(metrics, document).map((field) => ({
				name: field.name.value,
				choices: {
					...argumentsOf(unit, variables),
					...argumentsOf(metrics, variables),
					...argumentsOf(field, variables),
				} as Values,
			})),
		),
	);

/** The name under which the samples hold what a field asks for, given its choices. */
const keyOf = (field: FieldNode, variables: Values) => {
	const { itemIds, definitionId } = argumentsOf(field, variables);
	const name = field.name.value;
	if (name === "timePerState" && definitionId) return "timePerStateToReview";
	const isNarrowable = name === "timePerState" || name === "timeInState";
	return isNarrowable && (itemIds as number[] | undefined)?.length
		? `${name}Chosen`
		: name;
};

/** Only what was asked for, under the names it was asked by, as the server answers. */
const askedOf = (
	source: unknown,
	fields: readonly FieldNode[],
	question: Question,
): unknown => {
	if (Array.isArray(source))
		return source.map((entry) => askedOf(entry, fields, question));
	if (source === null || typeof source !== "object") return source;
	const names = [
		...new Set(fields.map(({ alias, name }) => (alias ?? name).value)),
	];
	return Object.fromEntries(
		names.map((name) => {
			const same = fields.filter(
				(field) => (field.alias ?? field.name).value === name,
			);
			const key = keyOf(same[0], question.variables);
			const inside = same.flatMap((field) => below(field, question.document));
			return [name, askedOf((source as Values)[key], inside, question)];
		}),
	);
};

const KNOWN_UNITS = new Map<string, Answers>([
	["1/7", sample.leafUnit],
	["3/12", sample.upperUnit],
]);

const NOT_FOUND = {
	errors: [{ message: "Not found", extensions: { code: "not-found" } }],
};

/** The server knows the two units of the samples and no other number. */
export const answerTo = (question: Question, instead?: Answers) => {
	const { level, number } = question.variables;
	const known = KNOWN_UNITS.get(`${level}/${number}`);
	return known
		? {
				data: askedOf(
					{ unit: instead ?? known },
					unitsAsked(question.document),
					question,
				),
			}
		: NOT_FOUND;
};
