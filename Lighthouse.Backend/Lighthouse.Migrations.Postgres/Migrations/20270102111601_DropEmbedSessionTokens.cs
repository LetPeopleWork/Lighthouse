using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20270102111601_DropEmbedSessionTokens : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmbedSessionTokens");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EmbedSessionTokens",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ApiKeyId = table.Column<int>(type: "integer", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                HandshakeConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                HandshakeNonceHash = table.Column<string>(type: "text", nullable: true),
                RedeemedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RefusalCode = table.Column<string>(type: "text", nullable: true),
                RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                SecretHash = table.Column<string>(type: "text", nullable: true),
                Subject = table.Column<string>(type: "text", nullable: true),
                TokenId = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmbedSessionTokens", x => x.Id);
                table.CheckConstraint("CK_EmbedSessionTokens_GrantOrRefusal", "(\"TokenId\" IS NOT NULL AND \"SecretHash\" IS NOT NULL AND \"RefusalCode\" IS NULL) OR (\"TokenId\" IS NULL AND \"SecretHash\" IS NULL AND \"RefusalCode\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_EmbedSessionTokens_ApiKeys_ApiKeyId",
                    column: x => x.ApiKeyId,
                    principalTable: "ApiKeys",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmbedSessionTokens_ApiKeyId",
            table: "EmbedSessionTokens",
            column: "ApiKeyId");

        migrationBuilder.CreateIndex(
            name: "IX_EmbedSessionTokens_HandshakeNonceHash",
            table: "EmbedSessionTokens",
            column: "HandshakeNonceHash");

        migrationBuilder.CreateIndex(
            name: "IX_EmbedSessionTokens_Subject",
            table: "EmbedSessionTokens",
            column: "Subject");

        migrationBuilder.CreateIndex(
            name: "IX_EmbedSessionTokens_TokenId",
            table: "EmbedSessionTokens",
            column: "TokenId",
            unique: true);
    }
}
