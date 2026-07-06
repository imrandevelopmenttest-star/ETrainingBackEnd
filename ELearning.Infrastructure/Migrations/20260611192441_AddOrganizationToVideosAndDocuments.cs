using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationToVideosAndDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "Videos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Videos_OrganizationId",
                table: "Videos",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_OrganizationId",
                table: "Documents",
                column: "OrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Organizations_OrganizationId",
                table: "Documents",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Videos_Organizations_OrganizationId",
                table: "Videos",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Organizations_OrganizationId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Videos_Organizations_OrganizationId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_OrganizationId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Documents_OrganizationId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Documents");
        }
    }
}
