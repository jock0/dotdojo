using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Sessions.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Kata_Level : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "level",
                schema: "sessions",
                table: "quiz_sessions",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "level",
                schema: "sessions",
                table: "quiz_sessions");
        }
    }
}
