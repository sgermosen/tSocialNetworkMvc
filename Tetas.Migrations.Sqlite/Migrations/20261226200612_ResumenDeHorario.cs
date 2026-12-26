using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tetas.Migrations.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class ResumenDeHorario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CaughtUpAt",
                table: "Users",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CaughtUpAt",
                table: "Users");
        }
    }
}
