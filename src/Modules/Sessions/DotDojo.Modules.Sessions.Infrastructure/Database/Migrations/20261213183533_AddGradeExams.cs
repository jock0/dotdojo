using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Sessions.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddGradeExams : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "grade",
                schema: "sessions",
                table: "quiz_sessions",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "passed",
                schema: "sessions",
                table: "quiz_sessions",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "question_themes",
                schema: "sessions",
                table: "quiz_sessions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "grade",
                schema: "sessions",
                table: "quiz_sessions");

            migrationBuilder.DropColumn(
                name: "passed",
                schema: "sessions",
                table: "quiz_sessions");

            migrationBuilder.DropColumn(
                name: "question_themes",
                schema: "sessions",
                table: "quiz_sessions");
        }
    }
}
