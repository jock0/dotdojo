using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Progression.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddGradeResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "grade_results",
                schema: "progression",
                columns: table => new
                {
                    session_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    learner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    grade = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    passed = table.Column<bool>(type: "bit", nullable: false),
                    correct = table.Column<int>(type: "int", nullable: false),
                    total = table.Column<int>(type: "int", nullable: false),
                    completed_on_utc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_grade_results", x => x.session_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_grade_results_learner_id",
                schema: "progression",
                table: "grade_results",
                column: "learner_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "grade_results",
                schema: "progression");
        }
    }
}
