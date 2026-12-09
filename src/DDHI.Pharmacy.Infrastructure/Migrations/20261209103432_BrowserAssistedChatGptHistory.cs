using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DDHI.Pharmacy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BrowserAssistedChatGptHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChatGptAnalysisRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    AuthorId = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    AnalysisId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Ciphertext = table.Column<string>(type: "text", nullable: false),
                    MedicineCount = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    OriginalSha256 = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ContentSha256 = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatGptAnalysisRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChatGptPolicyRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentJson = table.Column<string>(type: "text", nullable: false),
                    EditorId = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatGptPolicyRecords", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatGptAnalysisRecords_CreatedAt",
                table: "ChatGptAnalysisRecords",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ChatGptAnalysisRecords_OwnerId_AnalysisId_Version",
                table: "ChatGptAnalysisRecords",
                columns: new[] { "OwnerId", "AnalysisId", "Version" },
                unique: true);
            migrationBuilder.Sql("""
CREATE TRIGGER immutable_chatgpt_policies BEFORE UPDATE OR DELETE OR TRUNCATE ON "ChatGptPolicyRecords" FOR EACH STATEMENT EXECUTE FUNCTION ddhi_reject_immutable_change();
CREATE TRIGGER immutable_chatgpt_analyses BEFORE UPDATE OR DELETE OR TRUNCATE ON "ChatGptAnalysisRecords" FOR EACH STATEMENT EXECUTE FUNCTION ddhi_reject_immutable_change();
DO $$ BEGIN IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname='ddhi_runtime') THEN
 GRANT SELECT, INSERT ON "ChatGptPolicyRecords", "ChatGptAnalysisRecords" TO ddhi_runtime;
 REVOKE UPDATE, DELETE, TRUNCATE ON "ChatGptPolicyRecords", "ChatGptAnalysisRecords" FROM ddhi_runtime;
END IF; END $$;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)=>throw new InvalidOperationException("ChatGPT originals/history cannot be deleted by downgrade. Retain the additive tables during binary rollback or use approved backup recovery.");
    }
}
