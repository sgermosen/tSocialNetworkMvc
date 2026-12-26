using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tetas.Infraestructure.Migrations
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
                type: "datetime2",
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
