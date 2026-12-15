using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDojo.Modules.Diffusion.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_LinkedIn_Connection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "connections",
                schema: "diffusion",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    channel = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    author_urn = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    protected_access_token = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    scope = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    connected_on_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    expires_on_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    expiry_alert_sent_on_utc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_connections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "data_protection_keys",
                schema: "diffusion",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    friendly_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    xml = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_data_protection_keys", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_connections_channel",
                schema: "diffusion",
                table: "connections",
                column: "channel",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "connections",
                schema: "diffusion");

            migrationBuilder.DropTable(
                name: "data_protection_keys",
                schema: "diffusion");
        }
    }
}
