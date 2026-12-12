using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Progression.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Create_Database : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "progression");

            migrationBuilder.CreateTable(
                name: "completed_katas",
                schema: "progression",
                columns: table => new
                {
                    session_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    learner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    mode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    correct = table.Column<int>(type: "int", nullable: false),
                    total = table.Column<int>(type: "int", nullable: false),
                    duration = table.Column<TimeSpan>(type: "time", nullable: false),
                    completed_on_utc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_completed_katas", x => x.session_id);
                });

            migrationBuilder.CreateTable(
                name: "inbox_message_consumers",
                schema: "progression",
                columns: table => new
                {
                    inbox_message_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_message_consumers", x => new { x.inbox_message_id, x.name });
                });

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "progression",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    occurred_on_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    processed_on_utc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    error = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "learner_answers",
                schema: "progression",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    learner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    session_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    question_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    theme_code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    is_correct = table.Column<bool>(type: "bit", nullable: false),
                    answered_on_utc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_learner_answers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbox_message_consumers",
                schema: "progression",
                columns: table => new
                {
                    outbox_message_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_message_consumers", x => new { x.outbox_message_id, x.name });
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "progression",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    occurred_on_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    processed_on_utc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    error = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_completed_katas_learner_id",
                schema: "progression",
                table: "completed_katas",
                column: "learner_id");

            migrationBuilder.CreateIndex(
                name: "ix_learner_answers_learner_id_theme_code_answered_on_utc",
                schema: "progression",
                table: "learner_answers",
                columns: new[] { "learner_id", "theme_code", "answered_on_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_learner_answers_session_id_question_id",
                schema: "progression",
                table: "learner_answers",
                columns: new[] { "session_id", "question_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "completed_katas",
                schema: "progression");

            migrationBuilder.DropTable(
                name: "inbox_message_consumers",
                schema: "progression");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "progression");

            migrationBuilder.DropTable(
                name: "learner_answers",
                schema: "progression");

            migrationBuilder.DropTable(
                name: "outbox_message_consumers",
                schema: "progression");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "progression");
        }
    }
}
