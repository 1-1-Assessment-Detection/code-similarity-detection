using System;
using CodeSimilarity.Api.Data.Entities;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeSimilarity.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:ai_status", "skipped,pending,done,failed")
                .Annotation("Npgsql:Enum:risk_level", "low,medium,high")
                .Annotation("Npgsql:Enum:scan_language", "python,cpp")
                .Annotation("Npgsql:Enum:scan_source", "api,upload")
                .Annotation("Npgsql:Enum:scan_status", "queued,processing,done,failed");

            migrationBuilder.CreateTable(
                name: "scans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    public_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source = table.Column<ScanSource>(type: "scan_source", nullable: false),
                    assignment_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    language = table.Column<ScanLanguage>(type: "scan_language", nullable: false),
                    template_code = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<ScanStatus>(type: "scan_status", nullable: false, defaultValue: ScanStatus.Queued),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    pipeline_config = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scans", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "submissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    scan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    external_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    student_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_code = table.Column<string>(type: "text", nullable: false),
                    line_count = table.Column<int>(type: "integer", nullable: false),
                    parse_failed = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_submissions", x => x.id);
                    table.ForeignKey(
                        name: "FK_submissions_scans_scan_id",
                        column: x => x.scan_id,
                        principalTable: "scans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pair_matches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    scan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    submission_a_id = table.Column<Guid>(type: "uuid", nullable: false),
                    submission_b_id = table.Column<Guid>(type: "uuid", nullable: false),
                    layer1_score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    segments = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                    ai_status = table.Column<AiStatus>(type: "ai_status", nullable: false, defaultValue: AiStatus.Skipped),
                    risk_level = table.Column<RiskLevel>(type: "risk_level", nullable: true),
                    ai_explanation = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pair_matches", x => x.id);
                    table.CheckConstraint("CK_pair_matches_submission_order", "submission_a_id < submission_b_id");
                    table.ForeignKey(
                        name: "FK_pair_matches_scans_scan_id",
                        column: x => x.scan_id,
                        principalTable: "scans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_pair_matches_submissions_submission_a_id",
                        column: x => x.submission_a_id,
                        principalTable: "submissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pair_matches_submissions_submission_b_id",
                        column: x => x.submission_b_id,
                        principalTable: "submissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ai_attempts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    pair_match_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prompt_version = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    attempt_no = table.Column<int>(type: "integer", nullable: false),
                    tool_calls = table.Column<string>(type: "jsonb", nullable: true),
                    raw_response = table.Column<string>(type: "text", nullable: true),
                    validation_error = table.Column<string>(type: "text", nullable: true),
                    prompt_tokens = table.Column<int>(type: "integer", nullable: true),
                    completion_tokens = table.Column<int>(type: "integer", nullable: true),
                    latency_ms = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ai_attempts", x => x.id);
                    table.ForeignKey(
                        name: "FK_ai_attempts_pair_matches_pair_match_id",
                        column: x => x.pair_match_id,
                        principalTable: "pair_matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ai_attempts_pair_match_id_attempt_no",
                table: "ai_attempts",
                columns: new[] { "pair_match_id", "attempt_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ai_attempts_prompt_version",
                table: "ai_attempts",
                column: "prompt_version");

            migrationBuilder.CreateIndex(
                name: "IX_pair_matches_scan_id_layer1_score",
                table: "pair_matches",
                columns: new[] { "scan_id", "layer1_score" });

            migrationBuilder.CreateIndex(
                name: "IX_pair_matches_scan_id_submission_a_id",
                table: "pair_matches",
                columns: new[] { "scan_id", "submission_a_id" });

            migrationBuilder.CreateIndex(
                name: "IX_pair_matches_scan_id_submission_a_id_submission_b_id",
                table: "pair_matches",
                columns: new[] { "scan_id", "submission_a_id", "submission_b_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pair_matches_scan_id_submission_b_id",
                table: "pair_matches",
                columns: new[] { "scan_id", "submission_b_id" });

            migrationBuilder.CreateIndex(
                name: "IX_pair_matches_submission_a_id",
                table: "pair_matches",
                column: "submission_a_id");

            migrationBuilder.CreateIndex(
                name: "IX_pair_matches_submission_b_id",
                table: "pair_matches",
                column: "submission_b_id");

            migrationBuilder.CreateIndex(
                name: "IX_scans_public_id",
                table: "scans",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_scans_status",
                table: "scans",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_submissions_scan_id_external_id",
                table: "submissions",
                columns: new[] { "scan_id", "external_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ai_attempts");

            migrationBuilder.DropTable(
                name: "pair_matches");

            migrationBuilder.DropTable(
                name: "submissions");

            migrationBuilder.DropTable(
                name: "scans");
        }
    }
}
