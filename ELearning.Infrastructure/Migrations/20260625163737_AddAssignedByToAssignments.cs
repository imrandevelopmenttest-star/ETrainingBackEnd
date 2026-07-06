using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignedByToAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedById",
                table: "UserTrainings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedById",
                table: "UserFolders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserTrainings_AssignedById",
                table: "UserTrainings",
                column: "AssignedById");

            migrationBuilder.CreateIndex(
                name: "IX_UserFolders_AssignedById",
                table: "UserFolders",
                column: "AssignedById");

            migrationBuilder.AddForeignKey(
                name: "FK_UserFolders_Users_AssignedById",
                table: "UserFolders",
                column: "AssignedById",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserTrainings_Users_AssignedById",
                table: "UserTrainings",
                column: "AssignedById",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserFolders_Users_AssignedById",
                table: "UserFolders");

            migrationBuilder.DropForeignKey(
                name: "FK_UserTrainings_Users_AssignedById",
                table: "UserTrainings");

            migrationBuilder.DropIndex(
                name: "IX_UserTrainings_AssignedById",
                table: "UserTrainings");

            migrationBuilder.DropIndex(
                name: "IX_UserFolders_AssignedById",
                table: "UserFolders");

            migrationBuilder.DropColumn(
                name: "AssignedById",
                table: "UserTrainings");

            migrationBuilder.DropColumn(
                name: "AssignedById",
                table: "UserFolders");
        }
    }
}
