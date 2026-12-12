using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Sessions.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Exam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ends_at_utc",
                schema: "sessions",
                table: "quiz_sessions",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ends_at_utc",
                schema: "sessions",
                table: "quiz_sessions");
        }
    }
}
