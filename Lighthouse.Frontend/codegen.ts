import type { CodegenConfig } from "@graphql-codegen/cli";

/** Turns the committed schema and the queries in the source into the types askGraphQl checks a question against. */
const config: CodegenConfig = {
	schema: "schema.graphql",
	documents: ["src/**/*.{ts,tsx}", "!src/generated/**", "!src/**/*.test.*"],
	ignoreNoDocuments: false,
	generates: {
		"src/generated/": {
			preset: "client",
			presetConfig: { fragmentMasking: false },
			config: {
				// The queries stay plain text, so no GraphQL library is shipped to the browser.
				documentMode: "string",
				enumsAsTypes: true,
				useTypeImports: true,
				// A scalar the schema gains later stops the generation until it is given a type here.
				strictScalars: true,
				scalars: { DateTime: "string", LocalDate: "string", UUID: "string" },
			},
		},
	},
};

export default config;
