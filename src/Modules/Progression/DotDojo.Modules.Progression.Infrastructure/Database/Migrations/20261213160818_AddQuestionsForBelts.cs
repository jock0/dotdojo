using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Progression.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionsForBelts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "questions",
                schema: "progression",
                columns: table => new
                {
                    question_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    version = table.Column<int>(type: "int", nullable: false),
                    theme_code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    points = table.Column<int>(type: "int", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_questions", x => x.question_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_questions_theme_code_is_active",
                schema: "progression",
                table: "questions",
                columns: new[] { "theme_code", "is_active" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "questions",
                schema: "progression");
        }
    }
}
