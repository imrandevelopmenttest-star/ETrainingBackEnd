using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditFieldsToTrainingAndSection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CreatedById",
                table: "Trainings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "Trainings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedById",
                table: "Trainings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByName",
                table: "Trainings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedById",
                table: "Sections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "Sections",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedById",
                table: "Sections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByName",
                table: "Sections",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Trainings_CreatedById",
                table: "Trainings",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Trainings_UpdatedById",
                table: "Trainings",
                column: "UpdatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_CreatedById",
                table: "Sections",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_UpdatedById",
                table: "Sections",
                column: "UpdatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Sections_Users_CreatedById",
                table: "Sections",
                column: "CreatedById",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Sections_Users_UpdatedById",
                table: "Sections",
                column: "UpdatedById",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Trainings_Users_CreatedById",
                table: "Trainings",
                column: "CreatedById",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Trainings_Users_UpdatedById",
                table: "Trainings",
                column: "UpdatedById",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sections_Users_CreatedById",
                table: "Sections");

            migrationBuilder.DropForeignKey(
                name: "FK_Sections_Users_UpdatedById",
                table: "Sections");

            migrationBuilder.DropForeignKey(
                name: "FK_Trainings_Users_CreatedById",
                table: "Trainings");

            migrationBuilder.DropForeignKey(
                name: "FK_Trainings_Users_UpdatedById",
                table: "Trainings");

            migrationBuilder.DropIndex(
                name: "IX_Trainings_CreatedById",
                table: "Trainings");

            migrationBuilder.DropIndex(
                name: "IX_Trainings_UpdatedById",
                table: "Trainings");

            migrationBuilder.DropIndex(
                name: "IX_Sections_CreatedById",
                table: "Sections");

            migrationBuilder.DropIndex(
                name: "IX_Sections_UpdatedById",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "UpdatedById",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "UpdatedByName",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "UpdatedById",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "UpdatedByName",
                table: "Sections");
        }
    }
}
