using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Sessions.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Learner_Id : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "learner_id",
                schema: "sessions",
                table: "quiz_sessions",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "learner_id",
                schema: "sessions",
                table: "quiz_sessions");
        }
    }
}
