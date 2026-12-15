using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Questions.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Question_Of_The_Day_Answers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "question_of_the_day_answers",
                schema: "questions",
                columns: table => new
                {
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    question_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    source = table.Column<string>(type: "nvarchar(253)", maxLength: 253, nullable: false),
                    channel = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    option = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    is_correct = table.Column<bool>(type: "bit", nullable: false),
                    count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_question_of_the_day_answers", x => new { x.day, x.question_id, x.source, x.channel, x.option, x.is_correct });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "question_of_the_day_answers",
                schema: "questions");
        }
    }
}
